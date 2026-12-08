using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class DramaCustomSequence : EClass
{
	public Card destCard;

	public Chara destChara;

	public Quest destQuest;

	public Thing destThing;

	public string idDefault;

	public string idCustom;

	public DramaSetup setup;

	public DramaSequence sequence;

	public List<DramaEvent> events;

	public DramaManager manager;

	public string StepDefault => idDefault;

	public string StepEnd => "end";

	public void Build(Chara c)
	{
		bool flag = idCustom == "Unique";
		bool flag2 = c.bio.IsUnderAge(c) || EClass.pc.bio.IsUnderAge(EClass.pc);
		bool isInGuild = Guild.Fighter.IsCurrentZone || Guild.Mage.IsCurrentZone || Guild.Thief.IsCurrentZone || Guild.Merchant.IsCurrentZone;
		string bird = (flag2 ? "bird" : "tail");
		_ = c.Name;
		string rumor = (c.IsPCParty ? GetTalk("sup") : GetRumor(c));
		Layer layer = null;
		bool flag3 = c.IsHumanSpeak || EClass.pc.HasElement(1640);
		bool num = !c.IsUnique || HasTopic("unique", c.id);
		if (!flag)
		{
			Step("Resident");
			_Talk("tg", () => rumor);
		}
		if (num && flag3)
		{
			DramaChoice choice = Choice2("letsTalk", StepDefault);
			choice.SetOnClick(delegate
			{
				sequence.firstTalk.funcText = () => rumor;
				List<Hobby> list = c.ListHobbies();
				Hobby hobby = ((list.Count > 0) ? list[0] : null);
				if (EClass.rnd(20) == 0 || EClass.debug.showFav)
				{
					if (EClass.rnd(2) == 0 || hobby == null)
					{
						GameLang.refDrama1 = c.GetFavCat().GetName().ToLower();
						GameLang.refDrama2 = c.GetFavFood().GetName();
						rumor = GetText(c, "general", "talk_fav");
						c.knowFav = true;
					}
					else
					{
						GameLang.refDrama1 = hobby.Name.ToLower();
						rumor = GetText(c, "general", "talk_hobby");
					}
				}
				else
				{
					rumor = GetRumor(c);
				}
				c.affinity.OnTalkRumor();
				choice.forceHighlight = true;
			}).SetCondition(() => c.interest > 0);
		}
		bool flag4 = false;
		if (!c.IsPCFaction && c.affinity.CanInvite() && !EClass._zone.IsInstance && c.c_bossType == BossType.none && !EClass.game.IsSurvival)
		{
			if ((c.trait.IsUnique || c.IsGlobal) && c.GetInt(111) == 0 && !c.IsPCFaction && c.trait.NeedBoutToJoin)
			{
				Choice2("daBout", "_bout");
				flag4 = true;
			}
			else
			{
				Choice2("daInvite", "_invite");
			}
		}
		foreach (Quest item in EClass.game.quests.list)
		{
			Quest _quest = item;
			if (!item.CanDeliverToClient(c))
			{
				continue;
			}
			QuestDeliver questDeliver = _quest as QuestDeliver;
			foreach (Thing item2 in questDeliver.ListDestThing())
			{
				Thing _t = item2;
				Choice2("daDeliver".lang(item.GetTitle() ?? "", _t.GetName(NameStyle.Full, questDeliver.num)), "_deliver").SetOnClick(delegate
				{
					destThing = _t;
					destQuest = _quest;
				}).SetOnTooltip(delegate(UITooltip a)
				{
					_t.WriteNote(a.note);
				});
			}
		}
		if (c.IsPCParty && !c.isSummon)
		{
			if (EClass._zone.IsPCFaction && c.homeBranch != EClass._zone.branch)
			{
				Choice2("daMakeHome", "_makeHome");
			}
			if (c.host == null && c.homeZone != null)
			{
				Choice2("daLeaveParty".lang(c.homeZone.Name), "_leaveParty");
			}
		}
		if (c.memberType != FactionMemberType.Livestock && !c.IsGuest())
		{
			Choice2("daQuest".lang(c.quest?.GetTitle() ?? ""), "_quest").SetCondition(() => c.quest != null);
			if (c.trait is TraitGuard)
			{
				EClass.pc.things.Foreach(delegate(Thing thing)
				{
					if (thing.isLostProperty)
					{
						Choice2("daLostProperty".lang(thing.Name), "_lostProperty").SetOnClick(delegate
						{
							destThing = thing;
						});
					}
				});
			}
			if (!c.isNonFarmable && (!c.IsPCParty || EClass._zone.IsPCFaction))
			{
				if (c.trait.CanGuide)
				{
					foreach (Quest item3 in EClass.game.quests.list)
					{
						if (!item3.IsRandomQuest)
						{
							continue;
						}
						Chara dest = ((item3.chara != null && item3.chara.IsAliveInCurrentZone) ? item3.chara : null);
						if (dest != null)
						{
							Choice2("daGoto".lang(dest.Name, item3.GetTitle() ?? ""), "_goto").SetOnClick(delegate
							{
								destCard = dest;
							});
						}
						if (!(item3 is QuestDeliver { IsDeliver: not false } questDeliver2) || questDeliver2.DestZone != EClass._zone || !EClass._zone.dictCitizen.ContainsKey(questDeliver2.uidTarget))
						{
							continue;
						}
						Chara dest2 = EClass._zone.FindChara(questDeliver2.uidTarget);
						if (dest2 != null)
						{
							Choice2("daGoto".lang(dest2.Name, item3.GetTitle() ?? ""), "_goto").SetOnClick(delegate
							{
								destCard = dest2;
							});
						}
					}
					if (GetListGuide().Count > 0)
					{
						Choice2("daGuide", "_Guide");
					}
				}
				if (!EClass._zone.IsUserZone)
				{
					if (c.trait is TraitGM_Mage && Guild.Mage.relation.rank >= 4)
					{
						Choice2("daChangeDomain", "_changeDomain").DisableSound();
					}
					if (c.trait.ShopType != ShopType.None)
					{
						if (!c.GetBool("disable_barter_choice"))
						{
							Choice2(c.trait.TextNextRestock, "_buy").DisableSound();
						}
						if (c.trait is TraitMerchantTravel && !c.IsPCFactionOrMinion && !c.isSummon)
						{
							Choice2("daRob", "_rob");
						}
					}
					if (c.trait.SlaverType != SlaverType.None)
					{
						Choice2(c.trait.TextNextRestockPet, "_buySlave").DisableSound();
					}
					if (c.trait.CopyShop != Trait.CopyShopType.None)
					{
						Choice2(("daCopy" + c.trait.CopyShop).lang(c.trait.NumCopyItem.ToString() ?? ""), "_copyItem").DisableSound();
					}
				}
				if (c.trait.HaveNews && c.GetInt(37) + 10080 < EClass.world.date.GetRaw())
				{
					Choice2("daNews", "_news");
				}
				if (!flag4 && !EClass._zone.IsInstance && !c.IsPCFaction && c.trait.CanBout && c.IsGlobal && c.GetInt(59) + 10080 < EClass.world.date.GetRaw())
				{
					Choice2("daBout", "_bout");
				}
				if (c.isDrunk || c.HasElement(1275) || EClass.debug.enable)
				{
					Choice2(flag2 ? "daBird" : "daTail", "_tail");
				}
				ConTransmuteHuman condition = EClass.pc.GetCondition<ConTransmuteHuman>();
				bool num2;
				if (condition == null)
				{
					if (EClass.pc.HasElement(1232) || EClass.pc.HasElement(1291))
					{
						goto IL_099d;
					}
					num2 = EClass.pc.HasCondition<StanceMama>();
				}
				else
				{
					num2 = condition.IsBaby;
				}
				if (num2)
				{
					goto IL_099d;
				}
				goto IL_09ae;
			}
			if (c.isDrunk || c.HasElement(1275) || EClass.debug.enable)
			{
				Choice2(flag2 ? "daBird" : "daTail", "_tail");
			}
		}
		goto IL_0dc7;
		IL_09fe:
		if (c.trait.CanRevive)
		{
			Choice2("daRevive", "_revive").DisableSound();
		}
		if (!c.trait.IDTrainer.IsEmpty() && !EClass._zone.IsUserZone && (Guild.GetCurrentGuild() == null || Guild.GetCurrentGuild().relation.IsMember()))
		{
			Choice2("daTrain", "_train").DisableSound();
		}
		if (c.trait.CanWhore)
		{
			Choice2(flag2 ? "daBirdBuy" : "daTailBuy", "_whore");
		}
		if (c.trait.CanHeal)
		{
			Choice2("daHeal", "_heal");
		}
		if (c.trait.CanServeFood)
		{
			Choice2("daFood", "_food");
		}
		if (c.trait is TraitInformer)
		{
			Choice2("daSellFame", "_sellFame");
		}
		if (EClass._zone.AllowInvest)
		{
			if (c.trait.CanInvestTown && Guild.GetCurrentGuild() == null)
			{
				Choice2("daInvest", "_investZone");
			}
			if (c.trait.CanInvest)
			{
				Choice2("daInvest", "_investShop");
			}
		}
		if (c.trait.CanIdentify)
		{
			Choice2("daIdentify", "_identify").DisableSound();
			Choice2("daIdentifyAll", "_identifyAll");
			Choice2("daIdentifySP", "_identifySP").DisableSound();
		}
		if (c.trait.CanPicklock)
		{
			if (c.Evalue(280) < 20)
			{
				c.elements.SetBase(280, 20);
			}
			foreach (Thing item4 in EClass.pc.things.List((Thing a) => a.c_lockLv > 0, onlyAccessible: true))
			{
				Thing _t2 = item4;
				Choice2("daPicklock".lang(_t2.Name), "_picklock").SetOnClick(delegate
				{
					destThing = _t2;
				});
			}
		}
		if (c.trait is TraitBanker)
		{
			Choice2("daDeposit", "_deposit");
		}
		if (c.IsMaid || (c.trait.CanInvestTown && (EClass._zone.source.faction == "mysilia" || EClass._zone.IsPCFaction)))
		{
			Choice2("daExtraTax", "_extraTax");
		}
		if ((c.trait is TraitMiko_Mifu || c.trait is TraitMiko_Nefu || c.trait is TraitEureka) && EClass.world.date.IsExpired(c.c_dateStockExpire))
		{
			Choice2("daBlessing", "_blessing");
		}
		goto IL_0dc7;
		IL_09ae:
		ConTransmuteHuman condition2 = c.GetCondition<ConTransmuteHuman>();
		bool num3;
		if (condition2 == null)
		{
			if (c.HasElement(1232))
			{
				goto IL_09ed;
			}
			num3 = c.HasElement(1291);
		}
		else
		{
			num3 = condition2.IsBaby;
		}
		if (num3)
		{
			goto IL_09ed;
		}
		goto IL_09fe;
		IL_099d:
		Choice2("daMama", "_mama");
		goto IL_09ae;
		IL_09ed:
		Choice2("daBaby", "_baby");
		goto IL_09fe;
		IL_0dc7:
		if (c.IsHomeMember())
		{
			if (c.IsMaid)
			{
				if (EClass.Branch.meetings.CanStartMeeting)
				{
					Choice2("daMeeting".lang(EClass.Branch.meetings.list.Count.ToString() ?? ""), "_meeting");
				}
				Choice2("daBuyLand", "_buyLand");
				Choice2("daChangeTitle", "_changeTitle");
			}
			if (c.noMove)
			{
				Choice2("enableMove", "_enableMove");
			}
			if (!c.IsPCParty && c.memberType != FactionMemberType.Livestock && c.trait.CanJoinParty)
			{
				Choice2("daJoinParty", "_joinParty");
			}
			if (!c.IsDisabled && (c.HasElement(1250) || (EClass.pc.IsMofuable && c.ability.Has(6627))))
			{
				Choice2("daSuck", "_suck");
			}
			Choice2("daFactionOther", "_factionOther");
		}
		if (c.trait is TraitLoytel && EClass.game.quests.Get<QuestDebt>() != null)
		{
			Choice2("daGreatDebt", "_greatDebt");
		}
		if (!flag)
		{
			Choice2("bye", "_bye");
			EnableCancel();
		}
		Step("_factionOther");
		Talk("what", StepDefault);
		if (!c.IsMarried || EClass.debug.enable)
		{
			foreach (Thing item5 in EClass.pc.things.List((Thing a) => !a.c_isImportant && !a.isEquipped && a.c_uidAttune == 0 && (a.id == "amulet_engagement" || a.id == "ring_engagement")))
			{
				Thing _t3 = item5;
				Choice("daMarry".lang(item5.Name), "_marry").SetOnClick(delegate
				{
					destThing = _t3;
				});
			}
		}
		if ((c.IsMarried && !c.c_love.IsWed) || EClass.debug.enable)
		{
			Choice("daWed", "_wed");
		}
		if (c.trait is TraitLoytel)
		{
			QuestDebt questDebt = EClass.game.quests.Get<QuestDebt>();
			if (questDebt != null && questDebt.gaveBill)
			{
				Choice("daGreatDebt2", "_greatDebt2");
			}
		}
		if (c.IsPCParty)
		{
			if (!c.isSummon)
			{
				Choice((c.GetInt(106) == 0) ? "daShutup" : "daShutup2", "_shutup");
				if (c.CanInsult() || c.GetInt(108) == 1)
				{
					Choice((c.GetInt(108) == 0) ? "daInsult" : "daInsult2", "_insult");
				}
			}
		}
		else if (!c.noMove)
		{
			Choice("disableMove", "_disableMove");
		}
		Choice((c.GetInt(123) == 0) ? "daSleepBeside" : "daSleepBeside2", "_sleepBeside");
		if (c.HasElement(1225))
		{
			Choice((c.GetInt(126) == 0) ? "daDisableLoyal" : "daDisableLoyal2", "_disableLoyal");
		}
		if (c.IsSlimeEvolvable || c.ability.Has(6603) || c.HasElement(1216))
		{
			Choice((c.GetInt(119) == 0) ? "daDisableFuck" : "daDisableFuck2", "_disableFuck");
		}
		if (c.GetInt(113) == 0)
		{
			Choice("daEquipSharedOff", "_toggleSharedEquip");
		}
		else
		{
			Choice("daEquipSharedOn", "_toggleSharedEquip");
		}
		if (!c.IsMaid && c.homeBranch == EClass.Branch)
		{
			Choice("daMakeMaid", "_daMakeMaid");
		}
		if (c.trait.CanBeBanished)
		{
			Choice("daBanish", "_depart");
		}
		Choice("daNothing", StepDefault, cancel: true);
		Step("_toggleSharedEquip");
		Method(delegate
		{
			c.SetInt(113, (c.GetInt(113) == 0) ? 1 : 0);
		});
		_Talk("tg", GetTopic(c, (c.GetInt(113) == 0) ? "shutup" : "shutup2"));
		End();
		Step("_daMakeMaid");
		Method(delegate
		{
			EClass.Branch.uidMaid = c.uid;
		});
		_Talk("tg", GetTopic(c, "becomeMaid"));
		End();
		Step("_joinParty");
		Method(delegate
		{
			if (!c.trait.CanJoinPartyResident)
			{
				GameLang.refDrama1 = c.GetBestAttribute().ToString() ?? "";
				TempTalkTopic("invite3", StepDefault);
			}
			else
			{
				EClass.pc.party.AddMemeber(c, showMsg: true);
			}
		});
		Talk("hired", StepEnd);
		Step("_leaveParty");
		Method(delegate
		{
			EClass.pc.party.RemoveMember(c);
			if (EClass.game.activeZone != c.homeZone)
			{
				EClass.pc.Say("tame_send", c, c.homeZone.Name);
				c.MoveZone(c.homeZone);
			}
		});
		Goto("_end");
		Step("_banish");
		Goto("_bye");
		Step("_makeLivestock");
		Method(delegate
		{
			c.memberType = FactionMemberType.Livestock;
		});
		Talk("becomeLivestock", StepEnd);
		Step("_makeResident");
		Method(delegate
		{
			c.memberType = FactionMemberType.Default;
		});
		Talk("becomeResident", StepEnd);
		Step("_depart");
		Talk("depart_choice", StepDefault);
		Choice("depart1", "_depart1");
		if (c.c_uniqueData == null && !c.trait.IsUnique && !c.IsAdventurer)
		{
			Choice("depart3", "_depart3");
		}
		Choice("depart2", "_depart2");
		Step("_depart1");
		Method(delegate
		{
			LayerDrama.Instance.SetOnKill(delegate
			{
				c.homeBranch.BanishMember(c);
			});
		});
		Talk("depart1", StepEnd);
		Step("_depart3");
		Method(delegate
		{
			LayerDrama.Instance.SetOnKill(delegate
			{
				c.homeBranch.BanishMember(c, skipMsg: false, sendback: false);
			});
		});
		Talk("depart1", StepEnd);
		Step("_depart2");
		Talk("depart2", StepDefault);
		Step("_gift");
		Talk("gift_good", null);
		End();
		Step("_goto");
		Method(delegate
		{
			GameLang.refDrama1 = destCard.Name;
			if (destCard == c)
			{
				TempTalkTopic("goto2", StepDefault);
			}
			else
			{
				TempTalkTopic("goto", "_goto2");
			}
		});
		Step("_goto2");
		Method(delegate
		{
			if (destCard.isChara && !PathManager.Instance.RequestPathImmediate(EClass.pc.pos, destCard.pos, EClass.pc).HasPath)
			{
				destCard.Teleport(EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false, allowInstalled: true, ignoreCenter: true) ?? EClass.pc.pos, silent: true, force: true);
			}
			EClass.pc.SetAIImmediate(new AI_Goto(destCard, 1));
			EInput.Consume(consumeAxis: false, 20);
		});
		End();
		Step("_rumor");
		Talk("rumor", StepDefault);
		Step("_lostProperty");
		Method(delegate
		{
			GameLang.refDrama1 = destThing.Name;
			destThing.Destroy();
			EClass.player.ModKarma(5);
		});
		_Talk("tg", GetTopic(c, "deliver_purse"), StepEnd);
		_ = c.quest;
		string text = ((!setup.forceJump.IsEmpty()) ? StepEnd : StepDefault);
		Step("_deliver");
		Method(delegate
		{
			GameLang.refDrama1 = destQuest.NameDeliver;
			destQuest.Deliver(c, destThing);
		});
		_Talk("tg", () => (destQuest != null) ? destQuest.GetTalkComplete().IsEmpty(GetTopic(c, (destQuest.bonusMoney > 0) ? "questCompleteDeliverExtra" : "questCompleteDeliver")) : "", StepEnd);
		Step("_quest");
		_Talk("tg", delegate
		{
			if (c.quest == null)
			{
				return "";
			}
			GameLang.refDrama1 = c.quest.RefDrama1;
			GameLang.refDrama2 = c.quest.RefDrama2;
			GameLang.refDrama3 = c.quest.RefDrama3;
			return (!taken()) ? c.quest.GetDetail() : c.quest.GetTalkProgress().IsEmpty(GetTopic(c, "questInProgress"));
		}, text);
		string text2 = "daAccept".lang();
		if (c.quest != null && c.quest.deadline != 0)
		{
			text2 += "hintDeadline".lang(c.quest.TextDeadline).ToLower();
		}
		Choice(text2, (c.quest != null && c.quest.UseInstanceZone) ? "_questAccept_instance" : "_questAccept").SetOnClick(delegate
		{
			EClass.game.quests.Start(c.quest);
		}).SetCondition(() => !taken() && EClass.game.quests.CountRandomQuest() < 5);
		Choice(text2, "_questFull").SetOnClick(delegate
		{
		}).SetCondition(() => !taken() && EClass.game.quests.CountRandomQuest() >= 5);
		Choice("daDecline", text).SetOnClick(RumorChill).SetCondition(() => !taken());
		if (c.quest != null && EClass.game.quests.Get(c.quest.uid) == null)
		{
			QuestSupply supply = c.quest as QuestSupply;
			if (supply != null)
			{
				foreach (Thing item6 in supply.ListDestThing())
				{
					Thing _t4 = item6;
					Choice("daDeliver".lang(supply.GetTitle() ?? "", _t4.GetName(NameStyle.Full, supply.num)), "_deliver").SetOnClick(delegate
					{
						EClass.game.quests.Start(c.quest);
						destThing = _t4;
						destQuest = supply;
					}).SetOnTooltip(delegate(UITooltip a)
					{
						_t4.WriteNote(a.note);
					});
				}
			}
		}
		EnableCancel(text);
		Step("_questAccept");
		_Talk("tg", GetTopic(c, "questAccept"), StepEnd);
		Step("_questAccept_instance");
		_Talk("tg", GetTopic(c, "questAccept"));
		Method(delegate
		{
			Zone z = c.quest.CreateInstanceZone(c);
			EClass.pc.MoveZone(z, ZoneTransition.EnterState.Center);
		}, null, StepEnd);
		Step("_questFull");
		_Talk("tg", GetTopic(c, "questFull"), text);
		Step("_greatDebt");
		Method(delegate
		{
			QuestDebt questDebt2 = EClass.game.quests.Get<QuestDebt>();
			if (!questDebt2.CanGiveBill())
			{
				TempTalkTopic("loytel_bill_give_wait", StepDefault);
			}
			else if (questDebt2.gaveBill)
			{
				TempTalkTopic("loytel_bill_give_given", StepDefault);
			}
			else
			{
				TempTalkTopic(questDebt2.GetIdTalk_GiveBill(), StepEnd);
				questDebt2.GiveBill();
			}
		});
		Step("_greatDebt2");
		Method(delegate
		{
			QuestDebt questDebt2 = EClass.game.quests.Get<QuestDebt>();
			TempTalkTopic("loytel_bill_give_lost", StepEnd);
			questDebt2.GiveBill();
		});
		Step("_shutup");
		Method(delegate
		{
			c.SetInt(106, (c.GetInt(106) == 0) ? 1 : 0);
		});
		_Talk("tg", GetTopic(c, (c.GetInt(106) == 0) ? "shutup" : "shutup2"));
		End();
		Step("_sleepBeside");
		Method(delegate
		{
			if (c.affinity.CanSleepBeside() || c.GetInt(123) == 1)
			{
				c.SetInt(123, (c.GetInt(123) == 0) ? 1 : 0);
			}
			else
			{
				TempTalkTopic("refuse", StepEnd);
			}
		});
		_Talk("tg", GetTopic(c, (c.GetInt(123) == 0) ? "ok" : "shutup"));
		End();
		Step("_marry");
		Method(delegate
		{
			if (!c.affinity.CanMarry())
			{
				TempTalkTopic("refuse", StepEnd);
			}
		});
		_Talk("tg", GetTopic(c, "marry"));
		Method(delegate
		{
			manager.layer.SetOnKill(delegate
			{
				destThing.Attune(c);
				destThing.elements.ModBase(484, 3);
				if (destThing.rarity < Rarity.Mythical)
				{
					destThing.rarity = Rarity.Mythical;
				}
				c.AddCard(destThing);
				c.TryEquip(destThing);
				GameLang.refDrama1 = EClass.world.date.year.ToString() ?? "";
				GameLang.refDrama2 = EClass.world.date.NameMonth ?? "";
				GameLang.refDrama3 = EClass._zone.Name;
				GameLang.refDrama4 = EClass.pc.NameBraced;
				GameLang.refDrama5 = c.NameBraced;
				LayerDrama.Activate("_adv", "general", "marry", c);
				Net.SendChatAsync(EClass.pc.NameTitled, "net_marriage".lang(EClass.pc.NameBraced, EClass._zone.Name, c.NameBraced), ChatCategory.Marriage, Lang.langCode).Forget();
			});
		});
		End();
		Step("_wed");
		Method(delegate
		{
			Thing deed = EClass.pc.things.Find("deed_wedding");
			if (deed == null && !EClass.debug.enable)
			{
				TempTalkTopic("wedding_deed", StepDefault);
			}
			else if (EClass._zone.IsInstance || !EClass._zone.IsPCFaction)
			{
				TempTalkTopic("wedding_zone", StepDefault);
			}
			else
			{
				TempTalkTopic("wedding_confirm", null);
				Choice("yes", delegate
				{
					TempTalkTopic("wedding_accept", null);
					if (deed != null)
					{
						deed.ModNum(-1);
					}
					if (c.c_love != null)
					{
						c.c_love.dateWedding = EClass.world.date.GetRaw();
					}
				});
				Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			}
		});
		Step("_wed2");
		Method(delegate
		{
			EClass.pc.BanishAllMinions();
			c.BanishAllMinions();
			if (!c.IsPCParty)
			{
				EClass.pc.party.AddMemeber(c);
			}
			foreach (Chara item7 in EClass.pc.party.members.ToList())
			{
				if (item7 != EClass.pc && item7 != c)
				{
					EClass.pc.party.RemoveMember(item7);
				}
			}
			if (c.host != null)
			{
				ActRide.Unride(EClass.pc, c == EClass.pc.parasite, talk: false);
			}
			Quest quest = Quest.Create("wedding", null, c, assignQuest: false);
			EClass.game.quests.Start(quest);
			Zone z = quest.CreateInstanceZone(c);
			EClass.pc.MoveZone(z, new ZoneTransition
			{
				state = ZoneTransition.EnterState.Exact,
				x = 50,
				z = 53
			});
			LayerDrama.Activate("_adv", "general", "wedding", c);
		});
		End();
		Step("_disableLoyal");
		Method(delegate
		{
			c.SetInt(126, (c.GetInt(126) == 0) ? 1 : 0);
		});
		_Talk("tg", GetTopic(c, (c.GetInt(126) == 0) ? "shutup" : "shutup2"));
		End();
		Step("_disableFuck");
		Method(delegate
		{
			c.SetInt(119, (c.GetInt(119) == 0) ? 1 : 0);
		});
		_Talk("tg", GetTopic(c, (c.GetInt(119) == 0) ? "shutup" : "shutup2"));
		End();
		Step("_suck");
		_Talk("tg", GetTalk("pervert4"));
		Method(delegate
		{
			if (c.HasElement(1250))
			{
				c.UseAbility("ActBloodsuck", EClass.pc);
			}
			else
			{
				c.Sniff(EClass.pc);
			}
			EClass.player.EndTurn();
		});
		End();
		Step("_insult");
		Method(delegate
		{
			c.SetInt(108, (c.GetInt(108) == 0) ? 1 : 0);
		});
		_Talk("tg", GetTopic(c, (c.GetInt(108) == 0) ? "insult" : "insult2"));
		Method(delegate
		{
			if (c.GetInt(108) == 1)
			{
				c.Talk("insult");
			}
		});
		End();
		Step("_makeHome");
		Method(delegate
		{
			EClass._zone.branch.AddMemeber(c);
		});
		_Talk("tg", GetTopic(c, "ok"));
		End();
		Step("_hire");
		Talk("rumor", StepDefault);
		Choice("daAccept", StepDefault).SetOnClick(delegate
		{
		});
		Choice("daDecline", StepDefault).SetOnClick(delegate
		{
		});
		Step("_invite");
		Method(delegate
		{
			if (!c.trait.CanInvite)
			{
				string[] recruitItems = c.source.recruitItems;
				if (!recruitItems.IsEmpty())
				{
					string[] array = recruitItems[0].Split('/');
					string reqId = array[0];
					int reqNum = array[1].ToInt();
					CardBlueprint.Set(CardBlueprint.Original);
					GameLang.refDrama1 = ThingGen.Create(reqId).SetNum(reqNum).Name;
					TempTalkTopic("inviteReq1", null);
					foreach (Thing t in EClass.pc.things.List((Thing thing) => thing.id == reqId && (thing.Num >= reqNum || EClass.debug.enable), onlyAccessible: true))
					{
						Thing _t5 = t;
						Choice("daDeliver".lang("", _t5.GetName(NameStyle.Full, _t5.Num)), delegate
						{
							t.ModNum(-reqNum);
							TempTalk("hired", StepEnd);
							EClass.Sound.Play("good");
							if (c.id == "mamani")
							{
								Chara chara = CharaGen.Create("mamani2");
								EClass._zone.AddCard(chara, EClass.pc.pos.GetNearestPoint());
								chara.isCopy = true;
								chara.MakeAlly();
							}
							else
							{
								c.MakeAlly();
							}
						}).SetOnTooltip(delegate(UITooltip a)
						{
							_t5.WriteNote(a.note);
						});
					}
					Choice("no2", StepDefault, cancel: true).SetOnClick(RumorChill);
				}
				else
				{
					TempTalkTopic("invite2", StepDefault);
				}
			}
			else if (c.GetBestAttribute() > EClass.pc.CHA && !EClass.debug.godMode)
			{
				GameLang.refDrama1 = c.GetBestAttribute().ToString() ?? "";
				TempTalkTopic("invite3", StepDefault);
			}
			else
			{
				TempTalkTopic("invite", null);
				Choice("yes", delegate
				{
					TempTalk("hired", StepEnd);
					EClass.Sound.Play("good");
					c.MakeAlly();
				});
				Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			}
		});
		Step("_Guide");
		Method(delegate
		{
			TempTalkTopic("guide", null);
			foreach (Card guide in GetListGuide())
			{
				Choice("daGotoGuide".lang(guide.Name, ""), "_goto").SetOnClick(delegate
				{
					destCard = guide;
				});
			}
			Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			TempCancel();
		});
		BackChill();
		Step("_tail");
		Method(delegate
		{
			TempTalkTopic(c.IsMarried ? "tail4" : (bird + "1"), null);
			Choice("yes2", delegate
			{
				TempTalkTopic(bird + "2", StepEnd);
				EClass.pc.SetAI(new AI_Fuck
				{
					target = c,
					sell = true
				});
			});
			Choice("no2", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_mama");
		Method(delegate
		{
			if (c.affinity.CanBecomeMama() || EClass.pc.faith == EClass.game.religions.MoonShadow || EClass.debug.enable)
			{
				Steam.GetAchievement(ID_Achievement.MAMA);
				string id = c.id;
				if (!(id == "farris"))
				{
					if (id == "quru")
					{
						Steam.GetAchievement(ID_Achievement.MAMA3);
					}
				}
				else
				{
					Steam.GetAchievement(ID_Achievement.MAMA2);
				}
				TempTalkTopic("mama_yes", StepEnd);
				EClass.pc.SetAI(new AI_Fuck
				{
					target = c,
					variation = AI_Fuck.Variation.MotherMilk
				});
			}
			else
			{
				TempTalkTopic("mama_no", StepDefault);
				RumorChill();
			}
		});
		Step("_baby");
		Method(delegate
		{
			if (c.affinity.CanBecomeMama() || EClass.pc.faith == EClass.game.religions.MoonShadow || EClass.debug.enable)
			{
				TempTalkTopic("baby_yes", StepEnd);
				EClass.pc.SetAI(new AI_Fuck
				{
					target = c,
					variation = AI_Fuck.Variation.MotherMilk,
					sell = true
				});
			}
			else
			{
				TempTalkTopic("baby_no", StepDefault);
				RumorChill();
			}
		});
		Step("_whore");
		Method(delegate
		{
			int costWhore = CalcMoney.Whore(c, EClass.pc);
			GameLang.refDrama1 = costWhore.ToString() ?? "";
			TempTalkTopic(bird + "3", null);
			Choice("yes2", delegate
			{
				if (EClass.pc.GetCurrency() < costWhore)
				{
					TempTalkTopic("nomoney", StepDefault);
				}
				else
				{
					SE.Pay();
					EClass.pc.ModCurrency(-costWhore);
					TempTalkTopic(bird + "2", StepEnd);
					EClass.pc.SetAI(new AI_Fuck
					{
						target = c
					});
				}
			});
			Choice("no2", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_picklock");
		Method(delegate
		{
			int cost = CalcMoney.Picklock(EClass.pc, destThing);
			GameLang.refDrama1 = cost.ToString() ?? "";
			TempTalkTopic("bird3", null);
			Choice("yes2", delegate
			{
				if (destThing.c_lockedHard)
				{
					TempTalkTopic("lockTooHard", StepDefault);
				}
				else if (EClass.pc.GetCurrency() < cost)
				{
					TempTalkTopic("nomoney", StepDefault);
				}
				else
				{
					SE.Pay();
					EClass.pc.ModCurrency(-cost);
					manager.layer.SetOnKill(delegate
					{
						c.PlaySound("lock_open");
						c.Say("lockpick_success", c, destThing);
						c.ModExp(280, 200 + destThing.c_lockLv * 20);
						destThing.c_lockLv = 0;
						if (destThing.isLostProperty)
						{
							EClass.player.ModKarma(-8);
						}
						destThing.isLostProperty = false;
					});
					TempTalkTopic(destThing.isLostProperty ? "lockpick_purse" : "bird2", StepEnd);
				}
			});
			Choice("no2", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_bloom");
		Method(delegate
		{
			TempTalkTopic("blooming1", null);
			foreach (Chara item8 in EClass.pc.party.members.Where((Chara chara) => chara.CanBloom()))
			{
				Chara c2 = item8;
				Choice("daBloom".lang(c2.Name), delegate
				{
					if (EClass._zone.influence < 10)
					{
						TempTalkTopic("blooming3", StepDefault);
					}
					else
					{
						EClass._zone.ModInfluence(-10);
						LayerDrama.Instance.SetOnKill(delegate
						{
							c.Talk("goodBoy");
							c2.Say("dingExp", c);
							c2.Talk("insulted");
							c2.SetFeat(1273, 1, msg: true);
							c2.PlayEffect("aura_heaven");
							c2.feat += 10;
							EClass.pc.PlaySound("pray");
						});
						TempTalkTopic("blooming2", StepEnd);
					}
				});
			}
			Choice("no2", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_buy");
		Method(delegate
		{
			if (c.id == "miral")
			{
				SE.Play("click_chat");
				if (EClass.pc.GetCurrency("medal") > 0)
				{
					TempTalkTopic("miral_medal", null);
				}
				else
				{
					TempTalkTopic("miral_medal2", StepDefault);
				}
			}
		});
		Method(delegate
		{
			if (c.trait is TraitMerchantBlack && Guild.Thief.relation.rank < 4 && (Guild.Thief.IsCurrentZone || (!(EClass._zone.id == "derphy") && !(EClass._zone.id == "kapul") && !EClass._zone.IsPCFaction)))
			{
				SE.Play("click_chat");
				TempTalkTopic("shop_blackmarket_noaccess", StepEnd);
			}
			else if (EClass.player.IsCriminal && !EClass._zone.AllowCriminal && !EClass._zone.IsPCFaction && !c.trait.AllowCriminal)
			{
				SE.Play("click_chat");
				TempTalkTopic("shop_criminal", StepEnd);
			}
			else
			{
				sequence.Exit();
				manager.layer.Close();
				c.trait.OnBarter();
				if ((bool)WidgetFeed.Instance)
				{
					WidgetFeed.Instance.Talk(c, "barter");
				}
				layer = EClass.ui.AddLayer(LayerInventory.CreateBuy(c, c.trait.CurrencyType, c.trait.PriceType));
			}
		}, () => !layer, StepDefault);
		Step("_buyPlan");
		Method(delegate
		{
			List<ResearchPlan> plans = new List<ResearchPlan>();
			foreach (SourceResearch.Row row in EClass.sources.researches.rows)
			{
				if (EClass.BranchOrHomeBranch.researches.IsListBarter(row.id))
				{
					plans.Add(ResearchPlan.Create(row.id));
				}
			}
			EClass.ui.AddLayer<LayerList>().ManualList(delegate(UIList list, LayerList l)
			{
				list.moldItem = Resources.Load<ItemGeneral>("UI/Element/Item/ItemGeneralBarter").transform;
				list.callbacks = new UIList.Callback<ResearchPlan, ItemGeneral>
				{
					onInstantiate = delegate(ResearchPlan a, ItemGeneral b)
					{
						b.button1.mainText.text = a.Name;
						UIItem uIItem = Util.Instantiate<UIItem>("UI/Element/Item/Extra/costBarter", b.layout);
						HomeResource.Cost c2 = new HomeResource.Cost(EClass.BranchOrHomeBranch.resources.money, a.source.money);
						uIItem.text1.SetText(c2.cost.ToString() ?? "", (c2.resource.value >= c2.cost) ? FontColor.Good : FontColor.Bad);
						uIItem.image1.sprite = c2.resource.Sprite;
						b.button1.SetTooltip(delegate(UITooltip t)
						{
							a.WriteNote(t.note);
						});
						b.button1.onClick.AddListener(delegate
						{
							if (c2.resource.value < c2.cost)
							{
								SE.Beep();
							}
							else
							{
								c2.resource.Mod(-c2.cost);
								plans.Remove(a);
								EClass.BranchOrHomeBranch.researches.AddPlan(a);
								SE.Pay();
								list.List(refreshHighlight: true);
							}
						});
						b.RebuildLayout(recursive: true);
					},
					onList = delegate
					{
						foreach (ResearchPlan item9 in plans)
						{
							list.Add(item9);
						}
					}
				};
			}).SetSize()
				.windows[0].AttachCurrency().Build(new UICurrency.Options
			{
				branchMoney = true
			});
		}, () => !layer, StepDefault);
		Step("_upgradeHearth");
		Method(delegate
		{
			int cost = EClass.Branch.GetUpgradeCost();
			GameLang.refDrama1 = Lang._currency(cost, "money");
			GameLang.refDrama2 = (EClass.Branch.lv + 1).ToString() ?? "";
			GameLang.refDrama3 = "hearth_dialog".lang(EClass.Branch.GetHearthHint(EClass.Branch.lv + 1));
			TempTalkTopic("upgrade_heath1", null);
			Choice("yes", delegate
			{
				if (EClass.pc.GetCurrency() < cost)
				{
					TempTalkTopic("nomoney", StepDefault);
				}
				else
				{
					EClass.pc.ModCurrency(-cost);
					SE.Pay();
					LayerDrama.Instance.SetOnKill(delegate
					{
						EClass.Branch.Upgrade();
					});
					TempTalkTopic("upgrade_heath2", StepEnd);
				}
			});
			Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_sellFame");
		Method(delegate
		{
			int cost = EClass.player.fame / 5;
			GameLang.refDrama1 = cost.ToString() ?? "";
			if (cost == 0)
			{
				TempTalkTopic("goto2", StepDefault);
			}
			else
			{
				TempTalkTopic("sellFame1", null);
				Choice("yes", delegate
				{
					EClass.pc.ModCurrency(cost);
					SE.Pay();
					EClass.player.ModFame(-cost);
					TempTalkTopic("sellFame2", StepDefault);
				});
				Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			}
		});
		Step("_investZone");
		Method(delegate
		{
			int cost = CalcMoney.InvestZone(EClass.pc);
			GameLang.refDrama1 = cost.ToString() ?? "";
			GameLang.refDrama2 = ((EClass._zone.investment < 0) ? int.MaxValue : EClass._zone.investment).ToString() ?? "";
			TempTalkTopic("invest1", null);
			Choice("yes", delegate
			{
				Invest(quick: false);
			});
			Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			Choice("quickInvest", delegate
			{
				Invest(quick: true);
			});
			void Invest(bool quick)
			{
				if (EClass.pc.GetCurrency() < cost)
				{
					TempTalkTopic("nomoney", StepDefault);
				}
				else
				{
					EClass.pc.ModCurrency(-cost);
					SE.Pay();
					EClass._zone.investment += cost;
					EClass._zone.ModDevelopment(5 + EClass.rnd(5));
					EClass._zone.ModInfluence(2);
					EClass.pc.ModExp(292, 100 + EClass._zone.development * 2);
					if (quick)
					{
						TempGoto("_investZone");
					}
					else
					{
						TempTalkTopic("invest2", StepDefault);
					}
				}
			}
		});
		Step("_investShop");
		Method(delegate
		{
			int cost = CalcMoney.InvestShop(EClass.pc, c);
			GameLang.refDrama1 = cost.ToString() ?? "";
			GameLang.refDrama2 = c.trait.ShopLv.ToString() ?? "";
			TempTalkTopic("invest_shop1", null);
			Choice("yes", delegate
			{
				Invest(quick: false);
			});
			Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			Choice("quickInvest", delegate
			{
				Invest(quick: true);
			});
			void Invest(bool quick)
			{
				if (EClass.pc.GetCurrency() < cost)
				{
					TempTalkTopic("nomoney", StepDefault);
				}
				else
				{
					EClass.pc.ModCurrency(-cost);
					SE.Pay();
					c.c_invest++;
					EClass._zone.ModInfluence(1);
					EClass.pc.ModExp(292, 50 + c.c_invest * 20);
					Guild.Merchant.AddContribution(5 + c.c_invest);
					if (quick)
					{
						TempGoto("_investShop");
					}
					else
					{
						TempTalkTopic("invest_shop2", StepDefault);
					}
				}
			}
		});
		Step("_changeTitle");
		Method(delegate
		{
			EClass.player.title = WordGen.Get("title");
			GameLang.refDrama1 = EClass.player.title;
			TempTalk("changeTitle", StepDefault);
		}, null, StepDefault);
		Step("_buyLand");
		Method(delegate
		{
			bool num4 = EClass._map.bounds.CanExpand(1);
			int costLand = CalcGold.ExpandLand();
			GameLang.refDrama1 = "";
			GameLang.refDrama2 = costLand.ToString() ?? "";
			if (!num4)
			{
				TempTalkTopic("expand3", StepDefault);
			}
			else
			{
				TempTalkTopic("expand1", StepDefault);
				Choice("yes", delegate
				{
					if (EClass.pc.GetCurrency("money2") < costLand)
					{
						TempTalkTopic("nomoney", StepDefault);
					}
					else
					{
						SE.Pay();
						EClass.pc.ModCurrency(-costLand, "money2");
						TempTalkTopic("expand2", StepDefault);
						EClass._map.bounds.Expand(1);
						SE.Play("good");
						EClass._map.RefreshAllTiles();
						WidgetMinimap.UpdateMap();
						ScreenEffect.Play("Firework");
					}
				});
				Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			}
		});
		Step("_meeting");
		Method(delegate
		{
			sequence.Exit();
			manager.layer.Close();
			EClass.Branch.meetings.Start();
		});
		End();
		Step("_give");
		Method(delegate
		{
			manager.Hide();
			layer = LayerDragGrid.CreateGive(c);
			layer.SetOnKill(manager.Show);
		}, () => !layer, StepDefault);
		Step("_blessing");
		Method(delegate
		{
			bool flag5 = c.trait is TraitMiko_Mifu;
			TempTalkTopic("blessing", StepEnd);
			LayerDrama.Instance.SetOnKill(delegate
			{
				foreach (Chara member in EClass.pc.party.members)
				{
					if (c.trait is TraitMiko_Mifu)
					{
						member.AddCondition<ConHolyVeil>()?.SetPerfume();
					}
					else if (c.trait is TraitMiko_Nefu)
					{
						member.AddCondition<ConEuphoric>()?.SetPerfume();
					}
					else
					{
						member.AddCondition<ConNightVision>()?.SetPerfume();
					}
					member.Say("blessing", member);
					member.PlaySound("pray");
					member.PlayEffect("holyveil");
				}
				c.isRestocking = true;
			});
			c.c_dateStockExpire = EClass.world.date.GetRaw() + (flag5 ? 180 : 180) * 1440;
		});
		Step("_train");
		Method(delegate
		{
			layer = EClass.ui.AddLayer<LayerList>().ManualList(delegate(UIList list, LayerList l)
			{
				list.moldItem = Resources.Load<ButtonElement>("UI/Element/Button/ButtonElementTrain").transform;
				list.callbacks = new UIList.Callback<Element, ButtonElement>
				{
					onClick = delegate(Element a, ButtonElement b)
					{
						int num4 = (EClass.pc.elements.HasBase(a.id) ? CalcPlat.Train(EClass.pc, a) : CalcPlat.Learn(EClass.pc, a));
						if (num4 == 0)
						{
							SE.Beep();
						}
						else if (EClass.pc.TryPay(num4, "plat"))
						{
							if (EClass.pc.elements.HasBase(a.id))
							{
								EClass.pc.elements.Train(a.id);
							}
							else
							{
								EClass.pc.elements.Learn(a.id);
							}
							list.Redraw();
							UIButton.TryShowTip();
						}
					},
					onRedraw = delegate(Element a, ButtonElement b, int i)
					{
						bool flag5 = EClass.pc.elements.HasBase(a.id);
						b.imagePotential.enabled = flag5;
						b.SetElement(EClass.pc.elements.GetElement(a.id) ?? a, EClass.pc.elements);
						int plat = EClass.pc.GetCurrency("plat");
						int cost = (EClass.pc.elements.HasBase(a.id) ? CalcPlat.Train(EClass.pc, a) : CalcPlat.Learn(EClass.pc, a));
						b.mainText.text = b.mainText.text + " " + (flag5 ? "" : ("notLearned".lang() + " "));
						b.subText2.text = ((cost == 0) ? "-" : (cost.ToString() ?? "")).TagColor(() => plat >= cost && cost != 0);
						b.RebuildLayout();
					},
					onInstantiate = delegate
					{
					},
					onList = delegate
					{
						foreach (SourceElement.Row item10 in EClass.sources.elements.rows.Where(delegate(SourceElement.Row a)
						{
							if (a.tag.Contains("unused"))
							{
								return false;
							}
							if (a.tag.Contains("guild"))
							{
								if (a.tag.Contains("fighter") && Guild.Fighter.IsCurrentZone)
								{
									return true;
								}
								if (a.tag.Contains("mage") && Guild.Mage.IsCurrentZone)
								{
									return true;
								}
								if (a.tag.Contains("thief") && Guild.Thief.IsCurrentZone)
								{
									return true;
								}
								if (a.tag.Contains("merchant") && Guild.Merchant.IsCurrentZone)
								{
									return true;
								}
								return false;
							}
							if (isInGuild)
							{
								return false;
							}
							return a.category == "skill" && a.categorySub == c.trait.IDTrainer;
						}).ToList())
						{
							list.Add(Element.Create(item10.id));
						}
					}
				};
			}).SetSize()
				.SetTitles("wTrain")
				.SetOnKill(SE.PopDrama);
			layer.windows[0].AttachCurrency().Build(new UICurrency.Options
			{
				plat = true
			});
		}, () => !layer, StepDefault);
		Step("_changeDomain");
		Method(delegate
		{
			layer = EClass.player.SelectDomain(SE.PopDrama);
		}, () => !layer, StepDefault);
		Step("_revive");
		Method(delegate
		{
			layer = EClass.ui.AddLayer(LayerPeople.Create<ListPeopleRevive>("h_revive"));
			layer.SetOnKill(SE.PopDrama);
			layer.windows[0].AttachCurrency().Build(new UICurrency.Options
			{
				money = true
			});
		}, () => !layer, StepDefault);
		Step("_buySlave");
		Method(delegate
		{
			LayerPeople.slaveToBuy = null;
			layer = EClass.ui.AddLayer(LayerPeople.Create<ListPeopleBuySlave>("h_invBuy", c));
			layer.SetOnKill(SE.PopDrama);
			layer.windows[0].AttachCurrency().Build(new UICurrency.Options
			{
				money = true
			});
			manager.Load();
		}, () => !layer, "_buySlaveConfirm");
		Step("_buySlaveConfirm");
		Method(delegate
		{
			Chara tc = LayerPeople.slaveToBuy;
			if (tc == null)
			{
				RumorChill();
			}
			else
			{
				int cost = CalcMoney.BuySlave(tc);
				GameLang.refDrama1 = cost.ToString() ?? "";
				GameLang.refDrama2 = tc.Name;
				TempTalkTopic("slave_buy", null);
				Choice("yes", delegate
				{
					if (!EClass.pc.TryPay(cost))
					{
						TempTalkTopic("nomoney", StepDefault);
					}
					else
					{
						GameLang.refDrama1 = tc.Name;
						EClass._zone.AddCard(tc, EClass.pc.pos.GetNearestPoint());
						tc.MakeAlly();
						c.GetObj<SlaverData>(5).list.Remove(tc);
						TempTalkTopic("slave_buy2", StepEnd);
					}
				}).DisableSound();
				Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			}
		});
		Goto(StepDefault);
		Step("_trade");
		Method(delegate
		{
			layer = EClass.ui.AddLayer(LayerInventory.CreateContainer(c));
		}, () => !layer, StepDefault);
		Step("_identify");
		Method(delegate
		{
			manager.Hide();
			c.trait.OnBarter();
			layer = LayerDragGrid.CreateIdentify(EClass.pc, superior: false, BlessedState.Normal, CalcMoney.Identify(EClass.pc, superior: false), -1);
			layer.SetOnKill(manager.Show);
		}, () => !layer, StepDefault);
		Step("_identifyAll");
		Method(delegate
		{
			int costIdentify = 0;
			int numIdentify = 0;
			int numSuperior = 0;
			EClass.pc.things.Foreach(delegate(Thing t)
			{
				if (!t.IsIdentified && t.c_IDTState != 1)
				{
					numIdentify++;
					costIdentify += CalcMoney.Identify(EClass.pc, superior: false);
				}
			});
			GameLang.refDrama1 = costIdentify.ToString() ?? "";
			GameLang.refDrama2 = numIdentify.ToString() ?? "";
			if (numIdentify == 0)
			{
				TempTalkTopic("appraise3", StepDefault);
			}
			else
			{
				TempTalkTopic("appraise1", StepDefault);
				Choice("yes", delegate
				{
					if (EClass.pc.GetCurrency() < costIdentify)
					{
						TempTalkTopic("nomoney", StepDefault);
					}
					else
					{
						SE.Pay();
						EClass.pc.ModCurrency(-costIdentify);
						foreach (Thing item11 in EClass.pc.things.List((Thing t) => !t.IsIdentified, onlyAccessible: true))
						{
							item11.Thing.Identify(show: false);
							if (!item11.IsInstalled)
							{
								numSuperior++;
							}
						}
						TempTalkTopic("appraise2", StepDefault);
					}
				});
				Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
			}
		});
		Step("_identifySP");
		Method(delegate
		{
			manager.Hide();
			c.trait.OnBarter();
			layer = LayerDragGrid.CreateIdentify(EClass.pc, superior: true, BlessedState.Normal, CalcMoney.Identify(EClass.pc, superior: true), -1);
			layer.SetOnKill(manager.Show);
		}, () => !layer, StepDefault);
		Step("_bout");
		Method(delegate
		{
			TempTalkTopic("bout1", StepDefault);
			Choice("yes", delegate
			{
				Zone z = SpatialGen.CreateInstance("field", new ZoneInstanceBout
				{
					uidTarget = c.uid,
					targetX = c.pos.x,
					targetZ = c.pos.z
				});
				c.SetGlobal();
				z.events.AddPreEnter(new ZonePreEnterBout
				{
					target = c
				});
				c.SetInt(59, EClass.world.date.GetRaw());
				LayerDrama.Instance.SetOnKill(delegate
				{
					EClass.pc.MoveZone(z, ZoneTransition.EnterState.Center);
				});
				TempTalkTopic("bout2", StepEnd);
			});
			Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
		}, null, StepDefault);
		Step("_rob");
		Method(delegate
		{
			TempTalkTopic("rob1", StepDefault);
			Choice("yes_rob", delegate
			{
				sequence.Exit();
				c.Talk("callGuards");
				foreach (Chara chara2 in EClass._map.charas)
				{
					if (chara2 == c || chara2.master == c)
					{
						chara2.SetHostility(Hostility.Enemy);
						chara2.DoHostileAction(EClass.pc.party.members.RandomItem());
					}
				}
				if (!EClass._zone.IsPCFaction && EClass._zone is Zone_Field)
				{
					EClass._zone.SetBGM(102);
				}
				EClass.player.ModKarma((!c.GetBool(129)) ? 1 : (-1));
				c.SetBool(129, enable: true);
			});
			Choice("no_rob", StepDefault, cancel: true).SetOnClick(RumorChill);
		}, null, StepDefault);
		Step("_news");
		Method(delegate
		{
			Zone zone = EClass.world.region.CreateRandomSite(EClass._zone, 5);
			if (zone == null)
			{
				TempTalkTopic("news2", null);
			}
			else
			{
				zone.isKnown = true;
				Msg.Say("discoverZone", zone.Name);
				GameLang.refDrama1 = zone.Name;
				TempTalkTopic("news1", null);
			}
			c.SetInt(37, EClass.world.date.GetRaw());
		});
		Method(delegate
		{
			manager.Load();
		}, null, StepDefault);
		Step("_heal");
		Method(delegate
		{
			int costHeal = CalcMoney.Heal(EClass.pc);
			GameLang.refDrama1 = costHeal.ToString() ?? "";
			TempTalkTopic("healer1", null);
			Choice("yes", delegate
			{
				if (EClass.pc.GetCurrency() < costHeal)
				{
					TempTalkTopic("nomoney", StepDefault);
				}
				else
				{
					SE.Pay();
					foreach (Chara member2 in EClass.pc.party.members)
					{
						ActEffect.Proc(EffectId.HealComplete, member2);
					}
					EClass.pc.ModCurrency(-costHeal);
					TempTalkTopic("healer2", StepEnd);
				}
			});
			Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_food");
		Method(delegate
		{
			int cost = CalcMoney.Meal(EClass.pc);
			GameLang.refDrama1 = cost.ToString() ?? "";
			TempTalkTopic("food1", null);
			Choice("yes", delegate
			{
				if (EClass.pc.hunger.GetPhase() <= 0)
				{
					TempTalkTopic("alreadyFull", StepDefault);
				}
				else
				{
					if (EClass.pc.GetCurrency() >= cost)
					{
						SE.Pay();
						EClass.pc.ModCurrency(-cost);
						TempTalkTopic("food2", StepDefault);
						{
							foreach (Chara member3 in EClass.pc.party.members)
							{
								if (member3.hunger.GetPhase() > 0)
								{
									FoodEffect.Proc(member3, ThingGen.Create("dish_lunch"), consume: false);
									member3.hunger.value = 0;
								}
							}
							return;
						}
					}
					TempTalkTopic("nomoney", StepDefault);
				}
			});
			Choice("no", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		int[] bankTier = new int[5] { 100, 1000, 10000, 100000, 1000000 };
		Step("_deposit");
		Method(delegate
		{
			sequence.Exit();
			manager.layer.Close();
			if ((bool)WidgetFeed.Instance)
			{
				WidgetFeed.Instance.Talk(c, "barter");
			}
			SE.Play("shop_open");
			layer = LayerInventory.CreateContainer(EClass.game.cards.container_deposit);
		}, () => !layer, StepDefault);
		End();
		Step("_copyItem");
		Method(delegate
		{
			sequence.Exit();
			manager.layer.Close();
			if ((bool)WidgetFeed.Instance)
			{
				WidgetFeed.Instance.Talk(c, "barter");
			}
			SE.Play("shop_open");
			c.trait.OnBarter();
			if (c.c_copyContainer == null)
			{
				c.c_copyContainer = ThingGen.Create("container_deposit");
			}
			int numCopyItem = c.trait.NumCopyItem;
			c.c_copyContainer.things.SetSize(numCopyItem, 1);
			layer = LayerInventory.CreateContainer<InvOwnerCopyShop>(c, c.c_copyContainer);
		}, () => !layer, StepDefault);
		End();
		int[] taxTier = new int[6] { 0, 1000, 2000, 5000, 10000, 20000 };
		Step("_extraTax");
		Method(delegate
		{
			GameLang.refDrama1 = Lang._currency(EClass.player.extraTax, "money");
			TempTalkTopic("extraTax", null);
			int[] array = taxTier;
			foreach (int num4 in array)
			{
				int _i = num4;
				Choice(Lang._currency(_i, showUnit: true), delegate
				{
					EClass.player.extraTax = _i;
					GameLang.refDrama1 = Lang._currency(_i, "money");
					TempTalkTopic("extraTax2", StepDefault);
				});
			}
			Choice("no2", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_withdraw");
		Method(delegate
		{
			int bankMoney = EClass.player.bankMoney;
			GameLang.refDrama1 = bankMoney.ToString() ?? "";
			TempTalkTopic("banker2", null);
			int[] array = bankTier;
			foreach (int num4 in array)
			{
				int _i = num4;
				if (EClass.player.bankMoney >= _i)
				{
					Choice(Lang._currency(_i, showUnit: true), delegate
					{
						SE.Pay();
						EClass.pc.ModCurrency(_i);
						EClass.player.bankMoney -= _i;
						TempTalkTopic("banker4", StepDefault);
					});
				}
			}
			Choice("no2", StepDefault, cancel: true).SetOnClick(RumorChill);
		});
		Step("_disableMove");
		Method(delegate
		{
			c.noMove = true;
			c.orgPos = new Point(c.pos);
			c.Talk("ok");
		});
		End();
		Step("_enableMove");
		Method(delegate
		{
			c.noMove = false;
			c.orgPos = null;
			c.Talk("thanks");
		});
		End();
		Step("_bye");
		Method(delegate
		{
			c.Talk("bye");
		});
		End();
		Step("_end");
		End();
		void BackChill()
		{
			Method(RumorChill, null, StepDefault);
		}
		string GetTalk(string id)
		{
			return c.GetTalkText(id);
		}
		void RumorChill()
		{
			rumor = GetTalk("chill");
		}
		void Talk(string idTalk, string idJump)
		{
			_Talk("tg", GetTalk(idTalk), idJump);
		}
		void TempCancel()
		{
			EnableCancel("back");
		}
		void TempTalk(string idTalk, string idJump)
		{
			_TempTalk("tg", GetTalk(idTalk), idJump);
		}
		void TempTalkTopic(string idTopc, string idJump)
		{
			_TempTalk("tg", GetTopic(c, idTopc), idJump);
		}
		bool taken()
		{
			if (c.quest != null)
			{
				return EClass.game.quests.list.Contains(c.quest);
			}
			return false;
		}
	}

	public string GetRumor(Chara c)
	{
		if (c.interest <= 0)
		{
			return GetText(c, "rumor", "bored");
		}
		if (HasTopic("unique", c.id))
		{
			return GetText(c, "unique", c.id);
		}
		if (EClass.rnd(2) == 0 && !c.trait.IDRumor.IsEmpty())
		{
			return GetText(c, "rumor", c.trait.IDRumor);
		}
		if (EClass.rnd(2) == 0 && HasTopic("zone", EClass._zone.id))
		{
			return GetText(c, "zone", EClass._zone.id);
		}
		if (EClass.rnd(2) == 0)
		{
			return GetText(c, "rumor", "interest_" + c.bio.idInterest.ToEnum<Interest>());
		}
		if (EClass.rnd(2) == 0)
		{
			return c.GetTalkText("rumor");
		}
		if (EClass.rnd(4) == 0)
		{
			return GetText(c, "rumor", "hint");
		}
		return GetText(c, "rumor", "default");
	}

	public bool HasTopic(string idSheet, string idTopic)
	{
		return Lang.GetDialogSheet(idSheet).map.ContainsKey(idTopic);
	}

	public string GetText(Chara c, string idSheet, string idTopic)
	{
		if (!idTopic.IsEmpty() && manager.customTalkTopics.ContainsKey(idTopic))
		{
			return manager.customTalkTopics[idTopic];
		}
		string[] dialog = Lang.GetDialog(idSheet, idTopic);
		if (!(idSheet != "unique"))
		{
			return dialog.RandomItem();
		}
		return c.ApplyTone(dialog.RandomItem());
	}

	public string GetTopic(Chara c, string idTopic = null)
	{
		return GetText(c, "general", idTopic);
	}

	public void BuildTextData()
	{
		Step("import");
		string[] array = setup.textData.Split(new string[1] { Environment.NewLine + Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			if (!(text == Environment.NewLine))
			{
				_Talk("", text.TrimStart(Environment.NewLine.ToCharArray()).TrimEnd(Environment.NewLine.ToCharArray()));
			}
		}
		End();
	}

	public DramaEvent Event(DramaEvent e)
	{
		events.Add(e);
		e.sequence = sequence;
		return e;
	}

	public void Step(string step)
	{
		Event(new DramaEvent
		{
			step = step
		});
	}

	public void Method(Action action, Func<bool> endFunc = null, string idJump = null)
	{
		Event(new DramaEventMethod(action)
		{
			endFunc = endFunc
		});
		if (!idJump.IsEmpty())
		{
			Event(new DramaEventGoto(idJump));
		}
	}

	public void End()
	{
		Event(new DramaEventGoto("end"));
	}

	public void Goto(string idJump)
	{
		Event(new DramaEventGoto(idJump));
	}

	public void GotoDefault()
	{
		Event(new DramaEventGoto(StepDefault));
	}

	public void _Talk(string idActor, string text, string idJump = null)
	{
		manager.lastTalk = Event(new DramaEventTalk
		{
			idActor = idActor,
			idJump = idJump,
			text = text
		}) as DramaEventTalk;
	}

	public void _Talk(string idActor, Func<string> funcText, string idJump = null)
	{
		manager.lastTalk = Event(new DramaEventTalk
		{
			idActor = idActor,
			idJump = idJump,
			funcText = funcText
		}) as DramaEventTalk;
	}

	public void _TempTalk(string idActor, string text, string idJump = null)
	{
		manager.lastTalk = Event(new DramaEventTalk
		{
			idActor = idActor,
			idJump = idJump,
			text = text,
			temp = true
		}) as DramaEventTalk;
		sequence.tempEvents.Add(manager.lastTalk);
	}

	public void TempGoto(string idJump = null)
	{
		sequence.tempEvents.Clear();
		sequence.Play(idJump);
	}

	public DramaChoice Choice(string lang, string idJump, bool cancel = false)
	{
		DramaChoice dramaChoice = new DramaChoice(lang.lang(), idJump);
		manager.lastTalk.AddChoice(dramaChoice);
		if (cancel)
		{
			EnableCancel(idJump);
		}
		return dramaChoice;
	}

	public DramaChoice Choice(string lang, Action onJump)
	{
		DramaChoice dramaChoice = new DramaChoice(lang.lang(), null);
		dramaChoice.onJump = onJump;
		manager.lastTalk.AddChoice(dramaChoice);
		return dramaChoice;
	}

	public DramaChoice Choice2(string lang, string idJump)
	{
		DramaChoice dramaChoice = new DramaChoice(lang.lang(), idJump);
		manager.lastTalk.AddChoice(dramaChoice);
		sequence.manager._choices.Add(dramaChoice);
		return dramaChoice;
	}

	public void EnableCancel(string idCancelJump = null)
	{
		manager.lastTalk.canCancel = true;
		manager.lastTalk.idCancelJump = idCancelJump;
	}

	public List<Card> GetListGuide()
	{
		List<Card> list = new List<Card>();
		foreach (Thing thing in EClass._map.things)
		{
			if (thing.IsInstalled && thing.trait.GuidePriotiy > 0)
			{
				list.Add(thing);
			}
		}
		foreach (Chara chara in EClass._map.charas)
		{
			if (!chara.IsPCParty && chara.trait.GuidePriotiy > 0)
			{
				list.Add(chara);
			}
		}
		list.Sort((Card a, Card b) => b.trait.GuidePriotiy - a.trait.GuidePriotiy);
		return list;
	}
}
