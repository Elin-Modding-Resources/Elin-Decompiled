using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LayerMoongate : ELayer
{
	private static readonly string[] buckets = new string[3] { "EN", "JP", "CN" };

	private static readonly string[] sortsNew = new string[2] { "moongate_sort_hot", "moongate_sort_created" };

	private static readonly string[] sortsAll = new string[4] { "moongate_sort_date", "moongate_sort_created", "moongate_sort_likes", "moongate_sort_visits" };

	private static readonly string[] filters = new string[4] { "all", "moongate_filter_enterable", "moongate_filter_fav", "moongate_filter_mine" };

	private static readonly int[] periods = new int[5] { 0, 1, 7, 30, 90 };

	private static int sortNew;

	private static int sortAll;

	private static int period;

	private static int filter;

	private static string idLang;

	private static (string key, int tab)? reopen;

	private static TraitMoongate gate;

	private static readonly HashSet<string> badCovers = new HashSet<string>();

	private static readonly HashSet<string> askedLikes = new HashSet<string>();

	public UIDynamicList listNew;

	public UIDynamicList listAll;

	public UIDynamicList listHistory;

	public UIHeader headerDate;

	public InputField inputSearch;

	public UIButton buttonClearSearch;

	public UIButton buttonEnter;

	public UIButton buttonFav;

	public UIButton buttonCopy;

	public UIButton buttonLike;

	public UIButton buttonDelete;

	public UIText textStatus;

	public UIScrollView panelScroll;

	public UINote panelNote;

	public UIItem infoTitle;

	public UIItem infoPreview;

	public UIItem infoStatus;

	public UIItem infoMark;

	public UIItem infoAuthor;

	public UIItem infoCat;

	public UIItem infoCreated;

	public UIItem infoDate;

	public UIItem infoSeq;

	public UIItem infoVersion;

	public UIItem infoSize;

	public UIItem infoId;

	public UIItem infoTags;

	public Sprite spriteNoPreview;

	public Sprite spriteVisited;

	public Sprite spriteLiked;

	private readonly Dictionary<Net.DownloadMeta, (string text, DateTime created, DateTime date)> cache = new Dictionary<Net.DownloadMeta, (string, DateTime, DateTime)>();

	private readonly Dictionary<string, Sprite> covers = new Dictionary<string, Sprite>();

	private readonly CancellationTokenSource cts = new CancellationTokenSource();

	private readonly bool[] dirty = new bool[3] { true, true, true };

	private readonly Dictionary<Net.DownloadMeta, Net.DownloadMeta> savedRows = new Dictionary<Net.DownloadMeta, Net.DownloadMeta>();

	private readonly HashSet<string> loadingBuckets = new HashSet<string>();

	private readonly HashSet<string> failedBuckets = new HashSet<string>();

	private readonly HashSet<string> pendingCovers = new HashSet<string>();

	private readonly Dictionary<Net.DownloadMeta, MapMetaData> savedMaps = new Dictionary<Net.DownloadMeta, MapMetaData>();

	private readonly Dictionary<string, List<Net.DownloadMeta>> maps = new Dictionary<string, List<Net.DownloadMeta>>();

	private readonly List<(Net.DownloadMeta m, string name)> coverQueue = new List<(Net.DownloadMeta, string)>();

	private readonly Dictionary<Net.DownloadMeta, DateTime> historyDates = new Dictionary<Net.DownloadMeta, DateTime>();

	private UIButton buttonSort;

	private UIButton buttonLang;

	private UIButton buttonPeriod;

	private UIButton buttonFilter;

	private UIButton buttonAdult;

	private string[] allowedCats;

	private string[] terms = Array.Empty<string>();

	private int coverDownloads;

	private string search = "";

	private string selectKey;

	private float timerSearch;

	private bool wasFocused;

	private bool saidFetchFail;

	private bool liking;

	private bool waitingSteam;

	private bool loadingHistory;

	private bool loadedSaved;

	private bool skipDeleteDialog;

	private bool noAdult;

	private bool loadingOwned;

	private bool deleting;

	private int Tab => windows[0].idTab;

	private bool IsOwnedFilter
	{
		get
		{
			if (Tab == 1)
			{
				return filter == 3;
			}
			return false;
		}
	}

	private UIDynamicList CurrentList => Tab switch
	{
		0 => listNew, 
		1 => listAll, 
		_ => listHistory, 
	};

	private Net.DownloadMeta SelectedMap => CurrentList.selectedObject as Net.DownloadMeta;

	private string[] ShownBuckets
	{
		get
		{
			if (ELayer.config.net.enable)
			{
				if (Tab != 2 && !idLang.IsEmpty())
				{
					return new string[1] { idLang };
				}
				return buckets;
			}
			return Array.Empty<string>();
		}
	}

	private bool IsLoadingMaps => ShownBuckets.Any(loadingBuckets.Contains);

	private static bool SortByCreated => sortAll == 1;

	private static string DirCover => CorePath.ZoneSaveUser + "cover/";

	private void LateUpdate()
	{
		if (timerSearch > 0f)
		{
			timerSearch -= Core.delta;
			if (timerSearch <= 0f)
			{
				timerSearch = 0f;
				terms = ModSearch.Terms(search);
				RefreshAllLists();
			}
		}
		if (waitingSteam && Net.SteamWaitSeconds == 0 && SelectedMap != null)
		{
			RefreshMarks(SelectedMap);
		}
		bool isFocused = inputSearch.isFocused;
		EventSystem current = EventSystem.current;
		if (wasFocused && !isFocused && (bool)current && current.currentSelectedGameObject == inputSearch.gameObject)
		{
			current.SetSelectedGameObject(null);
		}
		wasFocused = isFocused;
		int i = 0;
		int num = 0;
		for (; i < coverQueue.Count; i++)
		{
			(Net.DownloadMeta m, string name) tuple = coverQueue[i];
			Net.DownloadMeta item = tuple.m;
			string item2 = tuple.name;
			ItemMoongate comp = listNew.GetComp<ItemMoongate>(item);
			if (item != SelectedMap && (!comp || !comp.gameObject.activeInHierarchy))
			{
				coverQueue.RemoveAt(i--);
				pendingCovers.Remove(item2);
			}
			else
			{
				if (item != SelectedMap && !IsInView(comp))
				{
					continue;
				}
				bool flag = File.Exists(DirCover + item2);
				if (flag ? (num >= 2) : (coverDownloads >= 4))
				{
					continue;
				}
				coverQueue.RemoveAt(i--);
				if (!flag)
				{
					DownloadCoverAsync(item, item2).Forget();
					continue;
				}
				num++;
				pendingCovers.Remove(item2);
				Sprite sprite = ModPreview.Downscale(ReadCover(item2), 256).ToSprite();
				if ((bool)sprite)
				{
					covers[item2] = sprite;
				}
				RedrawCover(item);
			}
		}
	}

	private static string GetKey(Net.DownloadMeta m)
	{
		return m.uid.IsEmpty(m.id);
	}

	private static string GetSeqText(Net.DownloadMeta m)
	{
		if (m.seq <= 0)
		{
			return null;
		}
		return "v" + m.seq;
	}

	internal static DateTime ParseDate(string s)
	{
		if (!DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result))
		{
			return default(DateTime);
		}
		return result.UtcDateTime;
	}

	internal static string FormatDate(DateTime d, string format = "yyyy-MM-dd")
	{
		return d.ToLocalTime().ToString(format, CultureInfo.InvariantCulture);
	}

	private static bool IsVisited(Net.DownloadMeta m)
	{
		if (!m.uid.IsEmpty())
		{
			if (!Net.entered.ContainsKey(m.uid))
			{
				return Net.GetRating(m.uid).visited != null;
			}
			return true;
		}
		return false;
	}

	private static string GetLikeDisabledReason()
	{
		bool steamDisabled = Net.SteamDisabled;
		if (Net.SteamWaitSeconds < 0 && !steamDisabled)
		{
			return null;
		}
		if (Net.IsFeatureEnabled("like"))
		{
			if (!steamDisabled)
			{
				return null;
			}
			return Net.GetNetFeatureDisabledReason("steam");
		}
		return Net.GetNetFeatureDisabledReason("like");
	}

	private string GetTabDisabledReason()
	{
		object obj = ((Tab == 2) ? GetLikeDisabledReason() : ((IsOwnedFilter && ENetAdapter.Instance.SteamDisabled) ? Net.GetNetFeatureDisabledReason("steam") : null));
		if (obj == null)
		{
			if (!Net.IsFeatureEnabled("moongate"))
			{
				return Net.GetNetFeatureDisabledReason("moongate");
			}
			obj = null;
		}
		return (string)obj;
	}

	public static void Open(TraitMoongate t)
	{
		gate = t;
		ELayer.ui.AddLayer<LayerMoongate>();
	}

	public override string GetTextHeader(Window window)
	{
		return "moongate_browser".lang() + " (" + CurrentList.objects.Count + ")";
	}

	public override void OnInit()
	{
		Net.ownedMaps = null;
		noAdult = ELayer.config.net.noAdult;
		if (idLang == null)
		{
			idLang = ((ELayer.config.backer.filter == 0) ? "" : ENet.GetBucket(Lang.langCode));
		}
		allowedCats = gate.AllowedCat.Split(',');
		if (reopen.HasValue)
		{
			selectKey = reopen.Value.key;
			windows[0].idTab = reopen.Value.tab;
			reopen = null;
		}
		inputSearch.SetTextWithoutNotify("");
		if (inputSearch.placeholder is Text text)
		{
			text.text = "moongate_search".lang();
		}
		inputSearch.onValueChanged.AddListener(SetSearch);
		inputSearch.onSubmit.AddListener(SetSearch);
		buttonClearSearch.SetOnClick(delegate
		{
			SE.Click();
			inputSearch.SetTextWithoutNotify("");
			SetSearch("");
		});
		UIDynamicList[] array = new UIDynamicList[3] { listNew, listAll, listHistory };
		foreach (UIDynamicList l in array)
		{
			l.callbacks = new UIList.Callback<Net.DownloadMeta, ItemMoongate>
			{
				onClick = delegate(Net.DownloadMeta a, ItemMoongate b)
				{
					l.Select(a);
					l.dsv.refresh();
					ShowInfo(a);
				},
				onRedraw = delegate(Net.DownloadMeta a, ItemMoongate b, int i)
				{
					SetItem(a, b, l == listHistory);
				},
				onList = delegate
				{
					foreach (Net.DownloadMeta row in GetRows((!(l == listNew)) ? ((l == listAll) ? 1 : 2) : 0))
					{
						l.Add(row);
					}
				}
			};
		}
		buttonEnter.SetOnClick(EnterMap);
		buttonFav.SetOnClick(delegate
		{
			SE.Click();
			ELayer.player.ToggleFavMoongate(GetKey(SelectedMap));
			if (Tab != 1 && filter == 2)
			{
				dirty[1] = true;
			}
			CurrentList.dsv.refresh();
			ShowInfo(SelectedMap);
		});
		buttonCopy.SetOnClick(delegate
		{
			string key = GetKey(SelectedMap);
			SE.Click();
			GUIUtility.systemCopyBuffer = key;
			ELayer.ui.Say("mod_id_copied".lang(ENet.SanitizeChat(key)));
		});
		buttonDelete.SetOnClick(DeleteMap);
		infoPreview.button1.SetOnClick(delegate
		{
			ShowPreviewAsync().Forget();
		});
		buttonLike.SetOnClick(delegate
		{
			ToggleLikeAsync().Forget();
		});
		string[] shownBuckets = ShownBuckets;
		foreach (string bucket in shownBuckets)
		{
			LoadMapsAsync(bucket).Forget();
		}
		if (Net.SteamWaitSeconds == 0 && Net.history == null)
		{
			LoadHistoryAsync(start: false).Forget();
		}
		ShowInfo(null);
	}

	public override void OnSwitchContent(Window w)
	{
		bool flag = w.idTab == 1;
		w.ClearBottomButtons();
		buttonSort = ((w.idTab != 2) ? w.AddBottomButton("", delegate
		{
			SE.Click();
			if (Tab == 1)
			{
				sortAll = (sortAll + 1) % sortsAll.Length;
			}
			else
			{
				sortNew = (sortNew + 1) % sortsNew.Length;
			}
			RefreshList();
			RefreshButtons();
		}) : null);
		buttonLang = ((w.idTab != 2) ? w.AddBottomButton("", ShowLangMenu) : null);
		buttonPeriod = (flag ? w.AddBottomButton("", ShowPeriodMenu) : null);
		buttonFilter = (flag ? w.AddBottomButton("", delegate
		{
			SE.Click();
			filter = (filter + 1) % filters.Length;
			LoadOwnedMapsAsync().Forget();
			RefreshList();
			RefreshButtons();
		}) : null);
		buttonAdult = w.AddBottomButton("", delegate
		{
			SE.Click();
			noAdult = !noAdult;
			RefreshAllLists();
			RefreshButtons();
		});
		RefreshButtons();
		if (w.idTab == 2)
		{
			LoadSavedMaps();
			string[] shownBuckets = ShownBuckets;
			foreach (string text in shownBuckets)
			{
				if (!maps.ContainsKey(text) && !loadingBuckets.Contains(text))
				{
					LoadMapsAsync(text).Forget();
				}
			}
			if (Net.SteamWaitSeconds == 0 && !loadingHistory && Net.IsFeatureEnabled("moongate"))
			{
				LoadHistoryAsync(start: true).Forget();
			}
			dirty[2] = true;
		}
		LoadOwnedMapsAsync().Forget();
		if (dirty[w.idTab])
		{
			RefreshList();
			return;
		}
		CurrentList.dsv.refresh();
		ShowInfo(SelectedMap);
		RefreshStatus();
	}

	private async UniTaskVoid LoadMapsAsync(string bucket)
	{
		failedBuckets.Remove(bucket);
		loadingBuckets.Add(bucket);
		List<Net.DownloadMeta> list = await Net.GetFileListAsync(bucket);
		if (!this)
		{
			return;
		}
		loadingBuckets.Remove(bucket);
		if (list == null)
		{
			failedBuckets.Add(bucket);
		}
		else
		{
			list = (maps[bucket] = list.Where((Net.DownloadMeta m) => !Version.Get(m.version).IsBelow(ELayer.core.versionMoongate) && Net.ownedMaps?.Find((Net.DownloadMeta o) => o.uid == m.uid)?.purgeAt == null).ToList());
			foreach (Net.DownloadMeta item in list)
			{
				CacheMeta(item);
			}
		}
		dirty[2] = true;
		if (idLang.IsEmpty() || idLang == bucket)
		{
			dirty[0] = (dirty[1] = true);
		}
		if (ShownBuckets.Contains(bucket) && !IsLoadingMaps && !IsOwnedFilter)
		{
			if (Tab == 2 && selectKey == null)
			{
				selectKey = ((SelectedMap == null) ? null : GetKey(SelectedMap));
			}
			RefreshList();
		}
	}

	private void CacheMeta(Net.DownloadMeta m)
	{
		cache[m] = (string.Join(' ', m.title, m.name, m.id, m.uid, m.versionUid).ToLowerInvariant(), ParseDate(m.created), ParseDate(m.date));
	}

	private void LoadSavedMaps()
	{
		if (loadedSaved)
		{
			return;
		}
		loadedSaved = true;
		foreach (MapMetaData item in gate.ListSavedUserMap())
		{
			Net.DownloadMeta downloadMeta = new Net.DownloadMeta
			{
				id = item.idUser.IsEmpty(item.id),
				name = "-",
				title = item.name,
				tag = item.tag,
				version = item.version
			};
			savedMaps[downloadMeta] = item;
			cache[downloadMeta] = (string.Join(' ', downloadMeta.title, downloadMeta.id, Path.GetFileNameWithoutExtension(item.path)).ToLowerInvariant(), default(DateTime), item.date.ToUniversalTime());
		}
	}

	private async UniTaskVoid LoadHistoryAsync(bool start)
	{
		if (start)
		{
			loadingHistory = true;
		}
		bool flag = await Net.GetMapHistoryAsync(start);
		if (!this)
		{
			return;
		}
		if (start)
		{
			loadingHistory = false;
		}
		if (!flag)
		{
			if (Tab == 2)
			{
				RefreshStatus();
			}
			return;
		}
		dirty[2] = true;
		if (Tab == 2)
		{
			if (selectKey == null)
			{
				selectKey = ((SelectedMap == null) ? null : GetKey(SelectedMap));
			}
			RefreshList();
		}
		else
		{
			CurrentList.dsv.refresh();
			if (SelectedMap != null)
			{
				RefreshMarks(SelectedMap);
			}
		}
	}

	private async UniTaskVoid LoadOwnedMapsAsync()
	{
		if (!IsOwnedFilter || Net.ownedMaps != null || loadingOwned)
		{
			return;
		}
		loadingOwned = true;
		await Net.GetMyMapsAsync();
		if ((bool)this)
		{
			loadingOwned = false;
			if (IsOwnedFilter)
			{
				RefreshList();
			}
			else if (filter == 3)
			{
				dirty[1] = true;
			}
		}
	}

	private IEnumerable<Net.DownloadMeta> GetRows(int tab)
	{
		bool flag = tab == 1 && filter == 3;
		if (IsLoadingMaps && tab != 2 && !flag)
		{
			return Array.Empty<Net.DownloadMeta>();
		}
		DateTime now = DateTime.UtcNow;
		IEnumerable<Net.DownloadMeta> enumerable = ShownBuckets.Where(maps.ContainsKey).SelectMany((string b) => maps[b]);
		if (flag)
		{
			enumerable = ((ELayer.config.net.enable && Net.IsFeatureEnabled("moongate")) ? (Net.ownedMaps ?? new List<Net.DownloadMeta>()) : new List<Net.DownloadMeta>());
			foreach (Net.DownloadMeta item in enumerable)
			{
				if (!cache.ContainsKey(item))
				{
					CacheMeta(item);
				}
			}
		}
		IEnumerable<Net.DownloadMeta> enumerable2 = enumerable.Where((Net.DownloadMeta m) => (!noAdult || (!m.adult && !m.tag.HasTag("adult"))) && ModSearch.MatchText(cache[m].text, terms));
		switch (tab)
		{
		case 2:
		{
			ILookup<string, Net.DownloadMeta> lookup = (from m in ShownBuckets.Where(maps.ContainsKey).SelectMany((string b) => maps[b])
				where !m.uid.IsEmpty()
				select m).ToLookup((Net.DownloadMeta m) => m.uid);
			historyDates.Clear();
			savedRows.Clear();
			foreach (KeyValuePair<Net.DownloadMeta, MapMetaData> savedMap in savedMaps)
			{
				savedMap.Deconstruct(out var key, out var value);
				Net.DownloadMeta downloadMeta = key;
				MapMetaData mapMetaData = value;
				Net.DownloadMeta downloadMeta2 = lookup[mapMetaData.idUser ?? ""].FirstOrDefault() ?? downloadMeta;
				savedRows[downloadMeta2] = downloadMeta;
				SetLatest(downloadMeta2, cache[downloadMeta].date);
			}
			if (Net.history != null)
			{
				foreach (KeyValuePair<string, (string, string)> item2 in Net.history)
				{
					item2.Deconstruct(out var key2, out var value2);
					string key3 = key2;
					(string, string) tuple = value2;
					Net.DownloadMeta downloadMeta3 = lookup[key3].FirstOrDefault();
					if (downloadMeta3 != null)
					{
						SetLatest(downloadMeta3, ParseDate(tuple.Item1 ?? tuple.Item2));
					}
				}
			}
			return from m in historyDates.Keys
				where (!noAdult || (!m.adult && !m.tag.HasTag("adult"))) && ModSearch.MatchText(cache[m].text, terms)
				orderby ELayer.player.favMoongate.Contains(GetKey(m)) descending, historyDates[m] descending
				select m;
		}
		case 0:
		{
			List<Net.DownloadMeta> list = enumerable2.Where((Net.DownloadMeta m) => cache[m].created > now.AddDays(-30.0)).ToList();
			if (list.Count < 12)
			{
				list.AddRange((from m in enumerable2.Except(list)
					orderby cache[m].created descending
					select m).Take(12 - list.Count));
			}
			if (sortNew != 0)
			{
				return list.OrderByDescending((Net.DownloadMeta m) => cache[m].created);
			}
			return from m in list
				orderby m.likes descending, cache[m].created descending
				select m;
		}
		default:
			if (!flag)
			{
				enumerable2 = enumerable2.Where((Net.DownloadMeta m) => (period == 0 || (SortByCreated ? cache[m].created : cache[m].date) > now.AddDays(-period)) && (filter == 0 || ((filter != 1) ? ELayer.player.favMoongate.Contains(GetKey(m)) : CanEnter(m))));
			}
			return sortAll switch
			{
				1 => enumerable2.OrderByDescending((Net.DownloadMeta m) => cache[m].created), 
				2 => from m in enumerable2
					orderby m.likes descending, cache[m].created descending
					select m, 
				3 => from m in enumerable2
					orderby m.visits descending, cache[m].created descending
					select m, 
				_ => enumerable2.OrderByDescending((Net.DownloadMeta m) => cache[m].date), 
			};
		}
		void SetLatest(Net.DownloadMeta m, DateTime t)
		{
			historyDates[m] = ((historyDates.TryGetValue(m) > t) ? historyDates[m] : t);
		}
	}

	private bool IsSaved(Net.DownloadMeta m)
	{
		if (Tab == 2)
		{
			return savedRows.ContainsKey(m);
		}
		return false;
	}

	private bool CanEnter(Net.DownloadMeta m)
	{
		if (m.purgeAt == null && !m.hidden)
		{
			if (!IsSaved(m))
			{
				if (m.IsValidVersion())
				{
					return allowedCats.Contains(m.cat.IsEmpty("Home"));
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private void RefreshAllLists()
	{
		dirty[0] = (dirty[1] = true);
		RefreshList();
	}

	private void RefreshList()
	{
		UIDynamicList currentList = CurrentList;
		dirty[Tab] = false;
		currentList.List();
		Net.DownloadMeta downloadMeta = currentList.objects.FirstOrDefault() as Net.DownloadMeta;
		if (selectKey != null && !(IsOwnedFilter ? loadingOwned : IsLoadingMaps))
		{
			downloadMeta = currentList.objects.Cast<Net.DownloadMeta>().FirstOrDefault((Net.DownloadMeta o) => GetKey(o) == selectKey) ?? downloadMeta;
			selectKey = null;
		}
		currentList.Select(downloadMeta);
		currentList.Scroll((downloadMeta != null) ? currentList.GetIndex(downloadMeta) : 0);
		ShowInfo(downloadMeta);
		windows[0].SetCaption(GetTextHeader(windows[0]));
		RefreshStatus();
	}

	private void RefreshStatus()
	{
		object obj;
		if (Tab == 2 && terms.Length == 0 && savedMaps.Count == 0)
		{
			Dictionary<string, (string visited, string rated)> history = Net.history;
			if (history == null || history.Count <= 0)
			{
				obj = "moongate_history_empty";
				goto IL_0041;
			}
		}
		obj = "noResult";
		goto IL_0041;
		IL_0041:
		string text = (string)obj;
		bool isOwnedFilter = IsOwnedFilter;
		int count = CurrentList.objects.Count;
		object obj2;
		if ((!(isOwnedFilter ? loadingOwned : IsLoadingMaps) && (Tab != 2 || !loadingHistory)) || count != 0)
		{
			if (count <= 0)
			{
				if (ELayer.config.net.enable)
				{
					string tabDisabledReason = GetTabDisabledReason();
					obj2 = ((tabDisabledReason != null) ? tabDisabledReason : ((Tab == 2) ? text : ((isOwnedFilter ? (Net.ownedMaps == null) : ShownBuckets.All(failedBuckets.Contains)) ? "moongate_fetch_fail" : text)));
				}
				else
				{
					obj2 = "net_disabled";
				}
			}
			else
			{
				obj2 = null;
			}
		}
		else
		{
			obj2 = "moongate_loading";
		}
		string text2 = (string)obj2;
		textStatus.SetActive(text2 != null);
		if (text2 != null)
		{
			textStatus.SetText(text2.lang());
		}
		if (text2 == null && Tab != 2 && !isOwnedFilter && !saidFetchFail && !IsLoadingMaps && ShownBuckets.Any(failedBuckets.Contains))
		{
			saidFetchFail = true;
			ELayer.ui.Say(ShownBuckets.All(failedBuckets.Contains) ? "moongate_fetch_fail" : "moongate_fetch_partial");
		}
	}

	private void RefreshButtons()
	{
		if ((bool)buttonSort)
		{
			buttonSort.mainText.text = "sort".lang() + ": " + ((Tab == 1) ? sortsAll[sortAll] : sortsNew[sortNew]).lang();
		}
		if ((bool)buttonLang)
		{
			buttonLang.mainText.text = "moongate_lang".lang() + ": " + (idLang.IsEmpty() ? "all".lang() : idLang);
		}
		if ((bool)buttonPeriod)
		{
			buttonPeriod.mainText.text = "moongate_period".lang() + ": " + ((period == 0) ? "all" : ("moongate_period_" + period)).lang();
		}
		if ((bool)buttonFilter)
		{
			buttonFilter.mainText.text = "mod_filter".lang() + ": " + filters[filter].lang();
		}
		buttonAdult.mainText.text = "adultMap".lang() + ": " + (noAdult ? "moongate_adult_hide" : "moongate_adult_show").lang();
		headerDate.SetText(SortByCreated ? "moongate_col_created" : "moongate_col_date");
		windows[0].rectBottom.RebuildLayout(recursive: true);
	}

	private void ShowLangMenu()
	{
		SE.Click();
		UIContextMenu m = ELayer.ui.CreateContextMenu();
		string[] array = new string[4] { "EN", "JP", "CN", "" };
		foreach (string l in array)
		{
			m.AddButton(() => (!l.IsEmpty()) ? l : "all".lang(), delegate
			{
				m.Hide();
				idLang = l;
				string[] shownBuckets = ShownBuckets;
				foreach (string text in shownBuckets)
				{
					if (!maps.ContainsKey(text) && !loadingBuckets.Contains(text))
					{
						LoadMapsAsync(text).Forget();
					}
				}
				RefreshAllLists();
				RefreshButtons();
			});
		}
		m.Show();
	}

	private void ShowPeriodMenu()
	{
		SE.Click();
		UIContextMenu uIContextMenu = ELayer.ui.CreateContextMenu();
		int[] array = periods;
		for (int i = 0; i < array.Length; i++)
		{
			int p = array[i];
			uIContextMenu.AddButton((p == 0) ? "all" : ("moongate_period_" + p), delegate
			{
				period = p;
				RefreshList();
				RefreshButtons();
			});
		}
		uIContextMenu.Show();
	}

	private void SetItem(Net.DownloadMeta m, ItemMoongate item, bool history = false)
	{
		bool flag = m.uid.IsEmpty();
		(string, DateTime, DateTime) tuple = cache[m];
		string item2 = Net.GetRating(m.uid).rated;
		item.textTitle.SetText(item.textTitle.Fit(m.title.IsEmpty(m.id)), CanEnter(m) ? FontColor.ButtonGeneral : FontColor.Bad);
		item.textAuthor.SetText(item.textAuthor.Fit(m.name));
		item.textLikes.SetText(flag ? "-" : (m.likes.ToString() ?? ""));
		item.textVisits.SetText(flag ? "-" : (m.visits.ToString() ?? ""));
		if ((bool)item.textSeq)
		{
			item.textSeq.SetText(GetSeqText(m) ?? "-");
		}
		if ((bool)item.textDate)
		{
			item.textDate.SetText(FormatDate(history ? historyDates.TryGetValue(m) : (SortByCreated ? tuple.Item2 : tuple.Item3)));
		}
		else
		{
			item.textCreated.SetText(FormatDate(tuple.Item2, "MM-dd"));
		}
		item.imageFav.SetActive(ELayer.player.favMoongate.Contains(GetKey(m)));
		item.imageVisited.SetActive(item2 != null || IsVisited(m));
		item.imageVisited.sprite = ((item2 != null) ? spriteLiked : spriteVisited);
		if ((bool)item.image1)
		{
			item.image1.sprite = GetCover(m) ?? spriteNoPreview;
		}
	}

	private void ShowInfo(Net.DownloadMeta m)
	{
		panelNote.SetActive(m != null);
		buttonEnter.transform.parent.SetActive(m != null);
		if (m == null)
		{
			return;
		}
		List<string> list = new List<string>();
		if (m.purgeAt != null)
		{
			list.Add("moongate_status_deleted".lang(FormatDate(ParseDate(m.purgeAt))));
		}
		if (m.hidden)
		{
			list.Add("moongate_status_hidden".lang());
		}
		if (!IsSaved(m))
		{
			if (!m.IsValidVersion())
			{
				list.Add("moongate_status_version".lang(Version.Get(m.version).GetText()));
			}
			if (!allowedCats.Contains(m.cat.IsEmpty("Home")))
			{
				list.Add("moongate_status_cat".lang());
			}
		}
		(string, DateTime, DateTime) tuple = cache[m];
		UIText text = infoTitle.text1;
		text.SetText(m.title.IsEmpty(m.id));
		text.text = text.FitLines(text.text, 2);
		ShowCover(m);
		infoStatus.SetActive(list.Count > 0);
		infoStatus.text1.SetText(string.Join("\n", list));
		SetTopic(infoAuthor, m.name);
		SetTopic(infoCat, savedMaps.ContainsKey(m) ? null : m.cat.IsEmpty("Home"));
		SetTopic(infoCreated, (tuple.Item2 == default(DateTime)) ? null : FormatDate(tuple.Item2));
		SetTopic(infoDate, FormatDate(tuple.Item3));
		SetTopic(infoSeq, GetSeqText(m));
		SetTopic(infoVersion, (m.version > 0) ? Version.Get(m.version).GetText() : null);
		SetTopic(infoSize, (m.size > 0) ? m.size.ToAllocateString() : null);
		SetTopic(infoId, GetKey(m));
		SetTopic(infoTags, m.tag);
		buttonEnter.SetInteractableWithAlpha(list.Count == 0);
		buttonFav.mainText.text = (ELayer.player.favMoongate.Contains(GetKey(m)) ? "moongate_unfav" : "moongate_fav").lang();
		bool isOwnedFilter = IsOwnedFilter;
		bool flag = isOwnedFilter && !Net.IsFeatureEnabled("delete");
		buttonDelete.SetActive(IsSaved(m) || isOwnedFilter);
		buttonDelete.mainText.SetLang((m.purgeAt != null) ? "moongate_restore" : "delete");
		buttonDelete.SetInteractableWithAlpha(!flag && (!isOwnedFilter || !deleting));
		if (flag)
		{
			buttonDelete.interactable = true;
		}
		buttonDelete.tooltip.enable = flag;
		buttonDelete.tooltip.text = (flag ? Net.GetNetFeatureDisabledReason("delete") : null);
		RefreshMarks(m);
		panelScroll.content.anchoredPosition = Vector2.zero;
		static void SetTopic(UIItem item, string s)
		{
			item.text2.SetText(s.IsEmpty("-"));
		}
	}

	private void RefreshMarks(Net.DownloadMeta m)
	{
		(string visited, string rated) rating = Net.GetRating(m.uid);
		string item = rating.visited;
		string item2 = rating.rated;
		DateTime dateTime = ((item != null) ? ParseDate(item) : (IsVisited(m) ? DateTime.UtcNow : default(DateTime)));
		List<string> list = new List<string>();
		if (dateTime != default(DateTime))
		{
			list.Add("moongate_status_visited".lang(FormatDate(dateTime)));
		}
		if (item2 != null)
		{
			list.Add("moongate_status_liked".lang());
		}
		if (IsSaved(m))
		{
			list.Add("moongate_status_saved".lang());
		}
		infoMark.SetActive(list.Count > 0);
		infoMark.text1.SetText(string.Join("\n", list));
		bool flag = item2 != null || IsVisited(m) || Net.history == null;
		int steamWaitSeconds = Net.SteamWaitSeconds;
		string likeDisabledReason = GetLikeDisabledReason();
		buttonLike.SetActive((steamWaitSeconds >= 0 || likeDisabledReason != null) && !m.uid.IsEmpty() && !m.hidden && m.purgeAt == null);
		buttonLike.mainText.text = ((item2 != null) ? "moongate_unlike" : "moongate_like").lang();
		buttonLike.SetInteractableWithAlpha(likeDisabledReason == null && steamWaitSeconds == 0 && !liking && flag);
		if (likeDisabledReason != null || (steamWaitSeconds == 0 && !liking && !flag))
		{
			buttonLike.interactable = true;
		}
		buttonLike.tooltip.enable = likeDisabledReason != null || !flag;
		buttonLike.tooltip.lang = ((likeDisabledReason == null) ? "moongate_like_visit_first" : null);
		buttonLike.tooltip.text = likeDisabledReason;
		waitingSteam = steamWaitSeconds > 0;
		panelNote.Build();
	}

	private async UniTaskVoid ToggleLikeAsync()
	{
		Net.DownloadMeta selectedMap = SelectedMap;
		bool flag = Net.GetRating(selectedMap.uid).rated == null;
		if (GetLikeDisabledReason() != null || (flag && Net.history != null && !IsVisited(selectedMap)))
		{
			SE.BeepSmall();
			return;
		}
		SE.Click();
		liking = true;
		RefreshMarks(selectedMap);
		bool flag2 = await Net.SetMapLikedAsync(selectedMap, flag);
		if ((bool)this)
		{
			liking = false;
			if (!flag2)
			{
				SE.BeepSmall();
			}
			CurrentList.dsv.refresh();
			if (SelectedMap != null)
			{
				RefreshMarks(SelectedMap);
			}
		}
	}

	public static void AskLike(string uid)
	{
		if (uid.IsEmpty() || !Net.entered.TryGetValue(uid, out var m) || Net.SteamWaitSeconds != 0 || !Net.IsFeatureEnabled("like") || Net.GetRating(uid).rated != null || !askedLikes.Add(uid))
		{
			return;
		}
		Player obj = ELayer.player;
		obj.onStartZone = (Action)Delegate.Combine(obj.onStartZone, (Action)delegate
		{
			Dialog.YesNo("moongate_like_ask".lang(ENet.SanitizeChat(m.title.IsEmpty(m.id))), delegate
			{
				Net.SetMapLikedAsync(m, like: true).ContinueWith(delegate(bool ok)
				{
					if (ok)
					{
						ELayer.ui.Say("moongate_status_liked");
					}
				}).Forget();
			});
		});
	}

	private static string GetCoverName(Net.DownloadMeta m, bool thumb)
	{
		string mapCoverUrl = Net.GetMapCoverUrl(m, thumb);
		mapCoverUrl = mapCoverUrl?.Substring(mapCoverUrl.LastIndexOf('/') + 1);
		if (mapCoverUrl == null || !Regex.IsMatch(mapCoverUrl, "^[A-Za-z0-9_-]{12}\\.[0-9a-f]{12}(\\.s)?\\.png\\z"))
		{
			return null;
		}
		return mapCoverUrl;
	}

	private Sprite GetCover(Net.DownloadMeta m)
	{
		string coverName = GetCoverName(m, thumb: true);
		if (coverName == null || badCovers.Contains(coverName))
		{
			return null;
		}
		if (covers.TryGetValue(coverName, out var value))
		{
			return value;
		}
		if (pendingCovers.Add(coverName))
		{
			coverQueue.Add((m, coverName));
		}
		return null;
	}

	private void ShowCover(Net.DownloadMeta m)
	{
		infoPreview.image1.sprite = GetCover(m) ?? spriteNoPreview;
		infoPreview.image2.SetActive(infoPreview.image1.sprite == spriteNoPreview);
	}

	private bool IsInView(ItemMoongate item)
	{
		float num = item.transform.parent.Rect().anchoredPosition.y - listNew.dsv.contentAnchoredPosition;
		if (num > 0f - listNew.dsv.viewportSize)
		{
			return num < item.Rect().rect.height;
		}
		return false;
	}

	private void RedrawCover(Net.DownloadMeta m)
	{
		ItemMoongate comp = listNew.GetComp<ItemMoongate>(m);
		if ((bool)comp)
		{
			comp.image1.sprite = GetCover(m) ?? spriteNoPreview;
		}
		if (m == SelectedMap)
		{
			ShowCover(m);
		}
	}

	private async UniTaskVoid DownloadCoverAsync(Net.DownloadMeta m, string name)
	{
		string mapCoverUrl = Net.GetMapCoverUrl(m, thumb: true);
		if (mapCoverUrl == null)
		{
			pendingCovers.Remove(name);
			return;
		}
		Directory.CreateDirectory(DirCover);
		coverDownloads++;
		ENetResult<FileInfo> eNetResult = await ENet.DownloadAsync(mapCoverUrl, DirCover + name, null, 2097152L, cts.Token);
		if (!eNetResult.ok && eNetResult.errorReason != "canceled")
		{
			badCovers.Add(name);
		}
		if ((bool)this)
		{
			coverDownloads--;
			pendingCovers.Remove(name);
			RedrawCover(m);
		}
	}

	private static Texture2D ReadCover(string name)
	{
		try
		{
			ModPreview.PreviewType kind;
			Texture2D texture2D = ModPreview.LoadTexture(File.ReadAllBytes(DirCover + name), out kind);
			if ((bool)texture2D)
			{
				return texture2D;
			}
			File.Delete(DirCover + name);
		}
		catch (Exception message)
		{
			Debug.Log(message);
		}
		badCovers.Add(name);
		return null;
	}

	private async UniTaskVoid ShowPreviewAsync()
	{
		Net.DownloadMeta m = SelectedMap;
		string name = ((m == null) ? null : GetCoverName(m, thumb: false));
		if (name == null)
		{
			return;
		}
		if (badCovers.Contains(name))
		{
			SE.BeepSmall();
			return;
		}
		SE.Click();
		if (!File.Exists(DirCover + name))
		{
			UIButton b = infoPreview.button1;
			Directory.CreateDirectory(DirCover);
			b.SetInteractableWithAlpha(enable: false);
			ENetResult<FileInfo> eNetResult = await ENet.DownloadAsync(Net.GetMapCoverUrl(m, thumb: false), DirCover + name, null, 4194304L, cts.Token);
			if (!eNetResult.ok && eNetResult.errorReason != "canceled")
			{
				badCovers.Add(name);
			}
			if (!this)
			{
				return;
			}
			b.SetInteractableWithAlpha(enable: true);
			if (!eNetResult.ok)
			{
				SE.BeepSmall();
				return;
			}
			if (m != SelectedMap)
			{
				return;
			}
		}
		Texture2D tex = ReadCover(name);
		if (!tex)
		{
			SE.BeepSmall();
			return;
		}
		Sprite sprite = tex.ToSprite();
		LayerImage layerImage = ELayer.ui.AddLayer<LayerImage>();
		layerImage.SetImage(sprite);
		layerImage.SetOnKill(delegate
		{
			UnityEngine.Object.Destroy(sprite);
			UnityEngine.Object.Destroy(tex);
		});
	}

	private void EnterMap()
	{
		Net.DownloadMeta selectedMap = SelectedMap;
		string key = GetKey(selectedMap);
		int tab = Tab;
		SE.Click();
		if (IsSaved(selectedMap) && (savedMaps.ContainsKey(selectedMap) || !selectedMap.IsValidVersion()))
		{
			gate.LoadMap(savedMaps[savedRows[selectedMap]]);
			return;
		}
		TraitMoongate g = gate;
		CancellationTokenSource cts = new CancellationTokenSource();
		UniTask<bool> t = g.EnterMapAsync(selectedMap, cts.Token).Preserve();
		LayerProgress.StartAsync("Loading", t, delegate
		{
			cts.Cancel();
			Reopen();
		}).onComplete = delegate
		{
			if (!t.GetAwaiter().GetResult())
			{
				Reopen();
			}
		};
		void Reopen()
		{
			reopen = (key, tab);
			Open(g);
		}
	}

	private void DeleteMap()
	{
		Net.DownloadMeta m = SelectedMap;
		if (IsOwnedFilter)
		{
			if (!Net.IsFeatureEnabled("delete"))
			{
				SE.BeepSmall();
			}
			else if (m.purgeAt == null)
			{
				Dialog.YesNo("moongate_delete_ask".lang(ENet.SanitizeChat(m.title.IsEmpty(m.id))), delegate
				{
					SetDeletedAsync(m, delete: true).Forget();
				});
			}
			else
			{
				SE.Click();
				SetDeletedAsync(m, delete: false).Forget();
			}
			return;
		}
		if (skipDeleteDialog)
		{
			DeleteSaved();
			return;
		}
		Dialog.Choice("dialogDeleteGame", delegate(Dialog d)
		{
			d.AddButton("yes".lang(), DeleteSaved);
			d.AddButton("yesAndSkip".lang(), delegate
			{
				DeleteSaved();
				skipDeleteDialog = true;
			});
			d.AddButton("no".lang());
		});
		void DeleteSaved()
		{
			List<object> objects = CurrentList.objects;
			int num = objects.IndexOf(m);
			IO.DeleteFile(savedMaps[savedRows[m]].path);
			savedMaps.Remove(savedRows[m]);
			SE.Trash();
			if (objects.Count > 1)
			{
				selectKey = GetKey(objects[(num + 1 < objects.Count) ? (num + 1) : (num - 1)] as Net.DownloadMeta);
			}
			RefreshList();
		}
	}

	private async UniTaskVoid SetDeletedAsync(Net.DownloadMeta m, bool delete)
	{
		deleting = true;
		buttonDelete.SetInteractableWithAlpha(enable: false);
		bool flag = ((!delete) ? (await Net.RestoreMapAsync(m)) : (await Net.DeleteMapAsync(m)));
		bool flag2 = flag;
		if (!this)
		{
			return;
		}
		deleting = false;
		if (!flag2)
		{
			SE.BeepSmall();
		}
		else if (delete)
		{
			SE.Trash();
			foreach (List<Net.DownloadMeta> value in maps.Values)
			{
				foreach (Net.DownloadMeta item in value)
				{
					if (item.uid == m.uid)
					{
						cache.Remove(item);
					}
				}
				value.RemoveAll((Net.DownloadMeta o) => o.uid == m.uid);
			}
			dirty[2] = true;
			selectKey = ((SelectedMap == null) ? null : GetKey(SelectedMap));
			RefreshAllLists();
			return;
		}
		CurrentList.dsv.refresh();
		ShowInfo(SelectedMap);
	}

	private void SetSearch(string s)
	{
		search = s ?? "";
		timerSearch = 0.15f;
		buttonClearSearch.SetActive(!search.IsEmpty());
	}

	public override void OnKill()
	{
		gate = null;
		cts.Cancel();
		foreach (Sprite value in covers.Values)
		{
			UnityEngine.Object.Destroy(value.texture);
			UnityEngine.Object.Destroy(value);
		}
	}
}
