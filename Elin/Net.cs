using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Steamworks;
using UnityEngine;

public class Net : MonoBehaviour
{
	public class ChatLog : ENet.ChatLog
	{
	}

	public class BookData : ENet.BookData
	{
	}

	public class VoteLog : ENet.VoteLog
	{
	}

	public class DownloadMeta : ENet.MapMeta
	{
		public bool IsValidVersion()
		{
			return Version.Get(version).IsSameOrBelow(EClass.core.version);
		}
	}

	private const string DefaultUrlV1 = "https://net-static.lafrontier.dev/";

	public static bool isUploading;

	public static bool isSendingBook;

	public static List<DownloadMeta> ownedMaps;

	public static Dictionary<string, (string visited, string rated)> history;

	public static readonly Dictionary<string, DownloadMeta> entered = new Dictionary<string, DownloadMeta>();

	private static bool noSteam;

	private static List<BookData> bottles;

	private static List<BookData> letters;

	private static DateTime bookTime;

	public static bool ShowNetError
	{
		get
		{
			if (!EClass.core.config.test.showNetError)
			{
				return EClass.debug.enable;
			}
			return true;
		}
	}

	public static bool UseLocalServer
	{
		get
		{
			if (Application.isEditor)
			{
				return EClass.debug.useLocalNetServer;
			}
			return false;
		}
	}

	public static int SteamWaitSeconds
	{
		get
		{
			if (!EClass.core.config.net.enable || !EClass.core.config.net.sendEvent || BaseCore.IsOffline || noSteam)
			{
				return -1;
			}
			return ENetAdapter.Instance.SteamWaitSeconds;
		}
	}

	public static bool SteamDisabled
	{
		get
		{
			if (!EClass.core.config.net.enable || !EClass.core.config.net.sendEvent || BaseCore.IsOffline || noSteam || !ENetAdapter.Instance.SteamDisabled)
			{
				return false;
			}
			RefreshNetFeatures().Forget();
			return true;
		}
	}

	public static bool CanVote
	{
		get
		{
			if (SteamWaitSeconds >= 0)
			{
				return ENetAdapter.Instance.CanVote;
			}
			return false;
		}
	}

	public static bool CanSendBook
	{
		get
		{
			if (UGC && !isSendingBook)
			{
				if (SteamWaitSeconds != 0)
				{
					return SteamDisabled;
				}
				return true;
			}
			return false;
		}
	}

	public static bool UGC
	{
		get
		{
			if (!EClass.core.version.demo && EClass.core.config.net.enable)
			{
				return !EClass.core.config.net.noUGC;
			}
			return false;
		}
	}

	public static void Init()
	{
		isUploading = (isSendingBook = false);
		string text = null;
		try
		{
			text = ENet.NormalizeUrl(Core.GetElinIni()?.GetKey("net_url"));
		}
		catch (Exception message)
		{
			Debug.Log(message);
		}
		ENetAdapter.Instance.Init(text ?? "https://net-static.lafrontier.dev/");
		ENetAdapter.Instance.onTicketRequested = GetSteamTicketAsync;
	}

	private static bool CheckNetResult<T>(ENetResult<T> r)
	{
		if (!r.ok && ShowNetError && !r.errorReason.IsEmpty())
		{
			EClass.ui.Say(r.errorReason);
		}
		return r.ok;
	}

	public static UniTask RefreshNetFeatures()
	{
		if (!EClass.core.config.net.enable)
		{
			return UniTask.CompletedTask;
		}
		return ENetAdapter.Instance.RefreshNetFeaturesAsync();
	}

	public static bool IsFeatureEnabled(string f)
	{
		if (ENetAdapter.Instance.GetNetFeature(f).on)
		{
			return true;
		}
		RefreshNetFeatures().Forget();
		return false;
	}

	public static string GetNetFeatureDisabledReason(string f)
	{
		string item = ENetAdapter.Instance.GetNetFeature(f).reason;
		if (item == null)
		{
			return "net_unavailable".lang();
		}
		return "net_unavailableReason".lang(item);
	}

	private static async UniTask<bool> GetFeatureStatusAsync(string f)
	{
		if (!EClass.core.config.net.enable)
		{
			return false;
		}
		await RefreshNetFeatures();
		return IsFeatureEnabled(f);
	}

	public static async UniTask<bool> UploadFileAsync(string id, string name, string title, string path, string idLang, string cat = "Home", string tag = "")
	{
		if (!EClass.core.config.net.enable)
		{
			return false;
		}
		if (isUploading)
		{
			EClass.ui.Say("sys_uploadUploading");
			return false;
		}
		EClass.ui.Say("sys_uploadStart");
		isUploading = true;
		ENetResult<string> r;
		try
		{
			byte[] file = File.ReadAllBytes(path);
			r = await ENetAdapter.Instance.UploadMapAsync(id, name, title, file, idLang, cat, tag, EClass.core.version.GetInt());
		}
		catch (Exception ex)
		{
			r = ENetResult<string>.SetFailure(0L, ex.Message);
		}
		finally
		{
			isUploading = false;
		}
		Debug.Log(r.code + "/" + r.errorReason + "/" + r.value);
		if (!CheckNetResult(r))
		{
			EClass.ui.Say(GetUploadError(r));
			return false;
		}
		ownedMaps = null;
		EClass.ui.Say("sys_uploadSuccess");
		return true;
	}

	private static string GetUploadError(ENetResult<string> r)
	{
		string errorType = r.errorType;
		if (!(errorType == "feature_disabled"))
		{
			if (errorType == "quota_reached")
			{
				return "sys_uploadQuota";
			}
			long code = r.code;
			if ((code == 429 || code == 503) && r.retryAfter > 0)
			{
				LayerUploader.nextUpload = Math.Max(LayerUploader.nextUpload, (int)Time.realtimeSinceStartup + r.retryAfter);
				return "sys_uploadBusy";
			}
			switch (r.errorType)
			{
			case "too_large":
				return "sys_uploadTooLarge";
			case "blocked":
				return "sys_uploadBlocked";
			case "login_required":
				return "sys_uploadAuth";
			case "meta_mismatch":
			case "not_a_map":
				return "sys_uploadInvalid";
			default:
				return (r.code == 401 || (r.code == 0L && ENetAdapter.Instance.SteamWaitSeconds != 0)) ? "sys_uploadAuth" : "sys_uploadFail";
			}
		}
		return GetNetFeatureDisabledReason(IsFeatureEnabled("upload") ? "steam" : "upload");
	}

	public static async UniTask<FileInfo> DownloadFileAsync(DownloadMeta item, string path, CancellationToken ct = default(CancellationToken))
	{
		if (!(await GetFeatureStatusAsync("moongate")))
		{
			return null;
		}
		ENetResult<FileInfo> r = await ENetAdapter.Instance.DownloadMapAsync(item, path, ct);
		return CheckNetResult(r) ? r.value : null;
	}

	public static async UniTask<List<DownloadMeta>> GetFileListAsync(string idLang)
	{
		if (!(await GetFeatureStatusAsync("moongate")))
		{
			return null;
		}
		ENetResult<List<DownloadMeta>> r = await ENetAdapter.Instance.GetMapsAsync<DownloadMeta>(idLang);
		return CheckNetResult(r) ? r.value : null;
	}

	public static string GetMapCoverUrl(DownloadMeta m, bool thumb)
	{
		if (!EClass.core.config.net.enable || !IsFeatureEnabled("moongate"))
		{
			return null;
		}
		return ENetAdapter.Instance.GetUrl(thumb ? m.thumb : m.preview);
	}

	public static async UniTask<bool> GetMyMapsAsync()
	{
		if (!(await GetFeatureStatusAsync("moongate")))
		{
			return false;
		}
		ENetResult<List<DownloadMeta>> r = await ENetAdapter.Instance.GetMyMapsAsync<DownloadMeta>();
		if (CheckNetResult(r))
		{
			ownedMaps = r.value;
		}
		return r.ok;
	}

	public static async UniTask<bool> DeleteMapAsync(DownloadMeta m)
	{
		if (!EClass.core.config.net.enable || !IsFeatureEnabled("delete"))
		{
			return false;
		}
		ENetResult<string> r = await ENetAdapter.Instance.DeleteMapAsync(m.uid);
		if (!CheckNetResult(r))
		{
			EClass.ui.Say(GetMapError(r));
			return false;
		}
		m.purgeAt = r.value;
		EClass.ui.Say("sys_mapDeleted".lang(LayerMoongate.FormatDate(LayerMoongate.ParseDate(r.value))));
		return true;
	}

	public static async UniTask<bool> RestoreMapAsync(DownloadMeta m)
	{
		if (!EClass.core.config.net.enable || !IsFeatureEnabled("delete"))
		{
			return false;
		}
		ENetResult<string> r = await ENetAdapter.Instance.RestoreMap(m.uid);
		if (!CheckNetResult(r))
		{
			EClass.ui.Say(GetMapError(r));
			return false;
		}
		m.purgeAt = null;
		EClass.ui.Say("sys_mapRestored");
		return true;
	}

	private static string GetMapError(ENetResult<string> r)
	{
		switch (r.errorType)
		{
		case "feature_disabled":
			return GetNetFeatureDisabledReason(IsFeatureEnabled("delete") ? "steam" : "delete");
		case "quota_reached":
			return "sys_uploadQuota";
		case "deleted":
			return "sys_mapGone";
		default:
		{
			long code = r.code;
			return ((code == 429 || code == 503) && r.retryAfter > 0) ? "sys_uploadBusy" : "sys_mapFail";
		}
		}
	}

	public static (string visited, string rated) GetRating(string uid)
	{
		return history?.TryGetValue(uid) ?? default((string, string));
	}

	private static void SayErrorReason<T>(ENetResult<T> r)
	{
		if (r.code == 429)
		{
			EClass.ui.Say("sys_uploadBusy");
		}
		else
		{
			CheckNetResult(r);
		}
	}

	public static async UniTask<bool> GetMapHistoryAsync(bool start = true)
	{
		if (SteamWaitSeconds != 0 || !IsFeatureEnabled("like"))
		{
			return false;
		}
		ENetResult<Dictionary<string, (string, string)>> r = await ENetAdapter.Instance.GetHistoryAsync(start);
		if (r.ok)
		{
			history = r.value;
		}
		else if (start)
		{
			SayErrorReason(r);
		}
		return r.ok;
	}

	public static async UniTask<bool> SetMapLikedAsync(DownloadMeta m, bool like)
	{
		bool flag = SteamWaitSeconds < 0 || !IsFeatureEnabled("like");
		if (!flag)
		{
			bool flag2 = history == null;
			if (flag2)
			{
				flag2 = !(await GetMapHistoryAsync());
			}
			flag = flag2;
		}
		if (flag)
		{
			return false;
		}
		(string, string) rating = GetRating(m.uid);
		var (visited, _) = rating;
		if (rating.Item2 != null == like)
		{
			return true;
		}
		if (like && visited == null && !entered.ContainsKey(m.uid))
		{
			EClass.ui.Say("moongate_like_visit_first");
			return false;
		}
		ENetResult<string> r = await ENetAdapter.Instance.SetMapLiked(m.uid, like);
		if (!r.ok)
		{
			SayErrorReason(r);
			return false;
		}
		string text = DateTime.UtcNow.ToString("o");
		m.likes = Math.Max(0L, m.likes + (like ? 1 : (-1)));
		history[m.uid] = (visited ?? text, like ? text : null);
		return true;
	}

	public static async UniTaskVoid SetMapVisitedAsync(DownloadMeta m)
	{
		if (!m.uid.IsEmpty())
		{
			entered[m.uid] = m;
			if (EClass.core.config.net.enable && EClass.core.config.net.sendEvent && IsFeatureEnabled("moongate") && CheckNetResult(await ENetAdapter.Instance.SetMapVisited(m.uid)) && history != null)
			{
				history[m.uid] = (DateTime.UtcNow.ToString("o"), GetRating(m.uid).rated);
			}
		}
	}

	private static async UniTask<(string, Action)> GetSteamTicketAsync()
	{
		if (BaseCore.IsOffline || noSteam)
		{
			return default((string, Action));
		}
		HAuthTicket h = HAuthTicket.Invalid;
		string hex = null;
		bool done = false;
		using (Callback<GetTicketForWebApiResponse_t>.Create(delegate(GetTicketForWebApiResponse_t r)
		{
			if (!(r.m_hAuthTicket != h))
			{
				done = true;
				if (r.m_eResult == EResult.k_EResultOK && r.m_cubTicket > 0)
				{
					hex = BitConverter.ToString(r.m_rgubTicket, 0, Math.Min(r.m_cubTicket, r.m_rgubTicket.Length)).Replace("-", "");
				}
			}
		}))
		{
			try
			{
				h = SteamUser.GetAuthTicketForWebApi("elin-net");
			}
			catch (Exception arg)
			{
				Debug.LogError($"#net failed to get steam auth ticket\n{arg}");
				noSteam = true;
				return default((string, Action));
			}
			if (h == HAuthTicket.Invalid)
			{
				return default((string, Action));
			}
			float t = Time.realtimeSinceStartup;
			while (!done && Time.realtimeSinceStartup - t < 10f)
			{
				await UniTask.Yield();
			}
		}
		if (hex != null)
		{
			return (hex, Cancel);
		}
		Cancel();
		return default((string, Action));
		void Cancel()
		{
			try
			{
				SteamUser.CancelAuthTicket(h);
			}
			catch (Exception arg2)
			{
				Debug.LogError($"#net failed to cancel steam auth ticket\n{arg2}");
			}
		}
	}

	public static async UniTask<bool> SendVoteAsync(int index)
	{
		bool flag = SteamWaitSeconds >= 0;
		if (flag)
		{
			flag = CheckNetResult(await ENetAdapter.Instance.SendVoteAsync(index));
		}
		return flag;
	}

	public static async UniTask<List<VoteLog>> GetVoteAsync(string idLang)
	{
		if (!(await GetFeatureStatusAsync("vote")))
		{
			return new List<VoteLog>();
		}
		ENetResult<List<VoteLog>> r = await ENetAdapter.Instance.GetVoteAsync<VoteLog>(idLang);
		if (!CheckNetResult(r))
		{
			return new List<VoteLog>();
		}
		return r.value;
	}

	public static async UniTask<bool> SendChatAsync(string name, string msg, ChatCategory cat, string idLang)
	{
		if (EClass.core.version.demo || SteamWaitSeconds < 0 || !IsFeatureEnabled("chat"))
		{
			return false;
		}
		string lang = (EClass.debug.enable ? "DEBUG" : idLang);
		return CheckNetResult(await ENetAdapter.Instance.SendChat(name, msg, cat.ToString(), lang));
	}

	public static async UniTask<List<ChatLog>> GetChatAsync(string idLang)
	{
		if (!(await GetFeatureStatusAsync("chat")))
		{
			return null;
		}
		string lang = (EClass.debug.enable ? "DEBUG" : idLang);
		ENetResult<List<ChatLog>> eNetResult = await ENetAdapter.Instance.GetChatAsync<ChatLog>(lang);
		if (!eNetResult.ok)
		{
			return null;
		}
		foreach (ChatLog item in eNetResult.value)
		{
			item.msg = item.msg.ToTitleCase();
		}
		return eNetResult.value;
	}

	public static string GetBookDisabledReason()
	{
		if (IsFeatureEnabled("book"))
		{
			if (!SteamDisabled)
			{
				return null;
			}
			return GetNetFeatureDisabledReason("steam");
		}
		return GetNetFeatureDisabledReason("book");
	}

	public static async UniTask<string> SendBookAsync(string name, string msg, BookCategory cat, string idLang)
	{
		string key = ((cat == BookCategory.Letter) ? "letter" : "bottle");
		if (EClass.core.version.demo)
		{
			return (key + "_fail").lang();
		}
		string bookDisabledReason = GetBookDisabledReason();
		if (bookDisabledReason != null)
		{
			return bookDisabledReason;
		}
		if (SteamWaitSeconds < 0)
		{
			return (key + "_fail").lang();
		}
		string lang = (EClass.debug.enable ? "DEBUG" : idLang);
		Game lastGame = EClass.game;
		isSendingBook = true;
		ENetResult<string> r;
		try
		{
			r = await ENetAdapter.Instance.SendBook(name, msg, cat.ToString(), lang);
		}
		finally
		{
			isSendingBook = false;
		}
		if (!CheckNetResult(r))
		{
			return GetBookError(r, key);
		}
		if (lastGame != null && EClass.game == lastGame && !r.value.IsEmpty() && !UseLocalServer)
		{
			EClass.player.netBooks.Add(r.value);
		}
		return null;
	}

	private static string GetBookError(ENetResult<string> r, string key)
	{
		string errorType = r.errorType;
		if (!(errorType == "feature_disabled"))
		{
			if (errorType == "quota_reached")
			{
				return (key + "_full").lang();
			}
			return (key + ((r.code == 429 && SteamWaitSeconds == 0) ? "_wait" : "_fail")).lang();
		}
		return GetNetFeatureDisabledReason(IsFeatureEnabled("book") ? "steam" : "book");
	}

	public static async UniTask<List<BookData>> GetBookAsync(string idLang)
	{
		if (!(await GetFeatureStatusAsync("book")))
		{
			return null;
		}
		string lang = (EClass.debug.enable ? "DEBUG" : idLang);
		ENetResult<List<BookData>> eNetResult = await ENetAdapter.Instance.GetBookAsync<BookData>(lang);
		if (!eNetResult.ok)
		{
			return null;
		}
		foreach (BookData item in eNetResult.value)
		{
			item.msg = item.msg.ToTitleCase();
		}
		return eNetResult.value;
	}

	public static async UniTaskVoid RefreshBooksAsync()
	{
		if (!UGC)
		{
			return;
		}
		RefreshNetFeatures().Forget();
		if (DateTime.UtcNow < bookTime)
		{
			return;
		}
		bookTime = DateTime.UtcNow.AddMinutes(5.0);
		List<BookData> list = await GetBookAsync(Lang.langCode);
		if (list != null)
		{
			list.RemoveAll((BookData b) => b.msg.IsEmpty() || b.id.IsEmpty());
			bottles = list.FindAll((BookData b) => b.cat == "Bottle");
			letters = list.FindAll((BookData b) => b.cat == "Letter");
			if (UseLocalServer)
			{
				bookTime = DateTime.UtcNow.AddSeconds(10.0);
			}
			else
			{
				bookTime = DateTime.UtcNow.AddHours(1.0);
			}
		}
	}

	public static BookData GetRandomBook(BookCategory cat)
	{
		RefreshBooksAsync().Forget();
		List<BookData> list = ((cat == BookCategory.Letter) ? letters : bottles);
		if (EClass.game == null || !UGC || !IsFeatureEnabled("book"))
		{
			return null;
		}
		return list?.Where((BookData b) => !EClass.player.netBooks.Contains(b.id)).RandomItem();
	}
}
