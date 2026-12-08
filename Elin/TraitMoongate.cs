using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class TraitMoongate : Trait
{
	public UniTask<bool> test;

	private CancellationTokenSource _cts;

	public virtual string AllowedCat
	{
		get
		{
			if (!(EClass._zone is Zone_Tent))
			{
				return "Home,Dungeon,Town";
			}
			return "Tent";
		}
	}

	public override bool CanUse(Chara c)
	{
		if (EClass._zone.IsInstance || EClass._zone.dateExpire != 0 || EClass._zone.IsRegion || !owner.IsInstalled)
		{
			return false;
		}
		return true;
	}

	public override bool OnUse(Chara c)
	{
		if (EClass.core.version.demo)
		{
			Msg.SayNothingHappen();
			return false;
		}
		Core.TryWarnMod(delegate
		{
			CancellationTokenSource cancellationTokenSource = (_cts = new CancellationTokenSource());
			LayerProgress.StartAsync("Loading", UseMoongate(), cancellationTokenSource.Cancel);
		}, warn: false);
		return false;
	}

	public async UniTask<bool> UseMoongate()
	{
		CancellationToken ct = _cts?.Token ?? CancellationToken.None;
		_cts = null;
		string text = ENet.GetBucket(Lang.langCode);
		if (EClass.core.config.backer.filter == 0)
		{
			text = ((EClass.rnd(10) != 0) ? ((EClass.rnd(2) == 0) ? "JP" : "EN") : "CN");
		}
		Debug.Log(text);
		Net.DownloadMeta meta = null;
		try
		{
			List<Net.DownloadMeta> listOrg = await Net.GetFileListAsync(text);
			if (listOrg == null)
			{
				if (!EClass.core.config.net.enable)
				{
					EClass.ui.Say("net_disabled");
				}
				else if (!Net.IsFeatureEnabled("moongate"))
				{
					EClass.ui.Say(Net.GetNetFeatureDisabledReason("moongate"));
				}
				else
				{
					EClass.pc.SayNothingHappans();
				}
				return false;
			}
			listOrg = listOrg.Where((Net.DownloadMeta m) => m.IsValidVersion()).ToList();
			listOrg.ForeachReverse(delegate(Net.DownloadMeta m)
			{
				if (!AllowedCat.Split(',').Contains(m.cat.IsEmpty("Home")) || (EClass.core.config.net.noAdult && (m.adult || m.tag.HasTag("adult"))))
				{
					listOrg.Remove(m);
				}
			});
			if (listOrg.Count == 0)
			{
				EClass.pc.SayNothingHappans();
				return false;
			}
			List<MapMetaData> list = ListSavedUserMap();
			IList<Net.DownloadMeta> list2 = listOrg.Copy();
			foreach (MapMetaData item in list)
			{
				string text2 = item.idUser.IsEmpty(item.id);
				foreach (Net.DownloadMeta item2 in list2)
				{
					if ((item2.uid.IsEmpty(item2.id) == text2 && item2.version == item.version) || (EClass.core.config.net.noAdult && (item2.adult || item2.tag.HasTag("adult"))))
					{
						list2.Remove(item2);
						break;
					}
				}
			}
			Debug.Log(list2.Count);
			if (list2.Count == 0)
			{
				list2 = listOrg.Copy();
			}
			meta = list2.RandomItem();
			return await EnterMapAsync(meta, ct);
		}
		catch (Exception ex)
		{
			EClass.ui.Say(ex.Message);
			if (meta != null)
			{
				EClass.ui.Say("Invalid Usermap: " + ENet.SanitizeChat(meta.title) + "(" + ENet.SanitizeChat(meta.id) + ")");
			}
			return false;
		}
	}

	public async UniTask<bool> EnterMapAsync(Net.DownloadMeta meta, CancellationToken ct = default(CancellationToken))
	{
		_ = 1;
		try
		{
			await UniTask.Yield();
			if (ct.IsCancellationRequested)
			{
				return false;
			}
			if (EClass.pc.burden.GetPhase() == 4)
			{
				Msg.Say("returnOverweight");
				return false;
			}
			string idUser = meta.uid.IsEmpty(meta.id);
			Zone_User zone_User = EClass.game.spatials.Find((Zone_User z) => z.idUser == idUser);
			if (zone_User != null)
			{
				Net.SetMapVisitedAsync(meta).Forget();
				MoveZone(zone_User);
				return true;
			}
			FileInfo fileInfo = await Net.DownloadFileAsync(meta, CorePath.ZoneSaveUser, ct);
			if (ct.IsCancellationRequested)
			{
				return false;
			}
			Debug.Log(meta?.ToString() + "/" + meta.title + meta.id + "/" + meta.path + "/");
			Debug.Log(fileInfo?.ToString() + "/" + meta.name + "/" + meta.path);
			if (fileInfo == null || !Zone.IsImportValid(fileInfo.FullName))
			{
				Debug.Log("invalid");
				if (EClass.core.config.net.enable && !Net.IsFeatureEnabled("moongate"))
				{
					EClass.ui.Say(Net.GetNetFeatureDisabledReason("moongate"));
				}
				else
				{
					EClass.pc.SayNothingHappans();
				}
				return false;
			}
			Debug.Log("valid");
			MapMetaData metaData = Map.GetMetaData(fileInfo.FullName);
			metaData.idUser = idUser;
			Net.SetMapVisitedAsync(meta).Forget();
			LoadMap(metaData);
		}
		catch (Exception ex)
		{
			EClass.ui.Say(ex.Message);
			EClass.ui.Say("Invalid Usermap: " + ENet.SanitizeChat(meta.title) + "(" + ENet.SanitizeChat(meta.id) + ")");
			return false;
		}
		return true;
	}

	public void LoadMap(MapMetaData m)
	{
		if (EClass.pc.burden.GetPhase() == 4)
		{
			Msg.Say("returnOverweight");
			return;
		}
		Debug.Log("loading:" + m.name + "/" + m.path);
		Debug.Log(m.tag);
		string idUser = m.idUser.IsEmpty(m.id);
		Zone_User zone_User = EClass.game.spatials.Find((Zone_User z) => z.idUser == idUser);
		if (zone_User == null)
		{
			zone_User = SpatialGen.Create("user", EClass.world.region, register: true) as Zone_User;
			zone_User.path = m.path;
			zone_User.idUser = idUser;
			zone_User.dateExpire = EClass.world.date.GetRaw(1);
			zone_User.name = ENet.SanitizeChat(m.name);
			if (m.underwater)
			{
				zone_User.elements.SetBase(3606, 1);
			}
		}
		Debug.Log(zone_User);
		MoveZone(zone_User);
	}

	public void MoveZone(Zone zone)
	{
		zone.instance = new ZoneInstanceMoongate
		{
			uidZone = EClass._zone.uid,
			x = EClass.pc.pos.x,
			z = EClass.pc.pos.z
		};
		EClass.pc.MoveZone(zone, ZoneTransition.EnterState.Moongate);
	}

	public List<MapMetaData> ListSavedUserMap()
	{
		List<MapMetaData> list = new List<MapMetaData>();
		Dictionary<string, string> cachedMaps = ENet.GetCachedMaps(CorePath.ZoneSaveUser);
		foreach (FileInfo item in new DirectoryInfo(CorePath.ZoneSaveUser).GetFiles().Concat(MOD.listMaps))
		{
			if (!(item.Extension != ".z"))
			{
				MapMetaData metaData = Map.GetMetaData(item.FullName);
				if (metaData != null && metaData.IsValidVersion())
				{
					metaData.path = item.FullName;
					metaData.date = item.LastWriteTime;
					metaData.idUser = cachedMaps.TryGetValue(item.FullName);
					list.Add(metaData);
				}
			}
		}
		return list;
	}
}
