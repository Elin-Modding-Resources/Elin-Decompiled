using System;
using System.Collections.Generic;
using System.Linq;
using ReflexCLI.Attributes;
using Steamworks;
using UnityEngine;

[ConsoleCommandClassCustomizer("")]
public class CoreDebug : EScriptable
{
	[Serializable]
	public class StartSetting
	{
		public string race;

		public string job;

		public int lv;
	}

	public enum DebugHotkey
	{
		None,
		Block,
		Item,
		Decal,
		Act,
		Test,
		Anime
	}

	public enum StartLoadout
	{
		New,
		AllItem,
		FewItem
	}

	public enum StartParty
	{
		None,
		Farris,
		Full
	}

	public enum StartScene
	{
		Title,
		Survival,
		Zone,
		Home,
		Home_Cave,
		Story_Test,
		MeetFarris,
		NymelleBoss,
		AfterNymelle,
		Melilith,
		Tefra
	}

	public enum BodyCode
	{
		head = 30,
		neck = 31,
		torso = 32,
		back = 33,
		waist = 37,
		arm = 34,
		hand = 35,
		finger = 36,
		leg = 38,
		foot = 39,
		lightsource = 45,
		relic = 46
	}

	[Serializable]
	public class MatColorTest
	{
		public bool enable;

		public Color color;

		public int matColor;

		public ColorProfile profile;

		public void Update()
		{
			foreach (SourceMaterial.Row row in EClass.sources.materials.rows)
			{
				if (row != MATERIAL.sourceWaterSea)
				{
					MatColors matColors = profile.matColors.TryGetValue(row.alias);
					row.matColor = matColors.main;
					row.altColor = matColors.alt;
				}
			}
		}
	}

	public class DebugCommand
	{
		public Action action;

		public int cat;

		public string name;
	}

	[Header("Quick Start Setup")]
	public StartScene startScene;

	public StartLoadout startLoadout;

	public StartParty startParty;

	public int startHour;

	public StartSetting startSetting;

	public string startZone;

	[Header("System(Release)")]
	public bool showSceneSelector;

	[Header("System(Release)")]
	public bool skipModSync;

	public Lang.LangCode langCode;

	[Header("System")]
	public bool ignorePool;

	[Header("System")]
	public bool resetPlayerConfig;

	public bool dontUseThread;

	public bool useNewConfig;

	public bool ignoreAutoSave;

	public bool alwaysResetWindow;

	public bool validateData;

	public bool dontCompressSave;

	public bool skipMod;

	public bool useLocalNetServer;

	public string command;

	[Header("Input")]
	public bool debugInput;

	public bool keypadDebug;

	public DebugHotkey debugHotkeys;

	[Header("Util")]
	public int advanceMin;

	public bool testLOS;

	public bool testLOS2;

	public bool debugProps;

	public bool revealMap;

	public bool debugHoard;

	public bool revealInner;

	public bool ignorePopup;

	public bool skipEvent;

	public bool skipNerun;

	public bool showTone;

	public bool showExtra;

	public bool test;

	[Header("Game")]
	public bool godMode;

	public bool randomResource;

	public bool debugScatter;

	public bool _godBuild;

	public bool godCraft;

	public bool godFood;

	public bool ignoreBuildRule;

	public bool ignoreWeight;

	public bool autoIdentify;

	public bool allAbility;

	public bool allSkill;

	public bool allHomeSkill;

	public bool allArt;

	public bool allBGM;

	public bool ignoreEncounter;

	public bool returnAnywhere;

	public bool instaReturn;

	public bool travelAnywhere;

	public bool hidePCItemsInBuild;

	public bool autoAdvanceQuest;

	public bool enableMapPieceEditor;

	public bool testThingQuality;

	public int numResource;

	[Header("Game(Specific)")]
	public bool unlimitedInterest;

	public bool inviteAnytime;

	public bool marryAnytime;

	public bool showFav;

	public bool alwaysFavFood;

	public bool maxQuests;

	[Header("Progress")]
	public bool allRecipe;

	public bool allMenu;

	public bool allPolicy;

	public bool allStory;

	[Header("Log")]
	public bool logAdv;

	[Header("Log")]
	public bool logCombat;

	public bool logDice;

	[Header("Once")]
	public bool validatePref;

	[Header("Test")]
	public int param1;

	[Header("Test")]
	public int param2;

	public MatColorTest matColorTest;

	public bool boradcast;

	public bool testFixedColor;

	public Color32 fixedColor;

	private readonly List<int[]> resolutions = new List<int[]>
	{
		new int[2] { 1920, 1080 },
		new int[2] { 1366, 768 },
		new int[2] { 1280, 720 }
	};

	private Card animeDest;

	[NonSerialized]
	private int bidx;

	private bool bilinear;

	[NonSerialized]
	private string[] blines;

	public List<DebugCommand> commands = new List<DebugCommand>();

	[NonSerialized]
	public bool enable;

	public Fov fov = new Fov();

	private int indexResolution;

	private AnimeID lastAnime;

	private Emo lastEmo;

	private bool naked;

	[NonSerialized]
	private bool runtimeGodBuild;

	private int ttt;

	public bool godBuild
	{
		get
		{
			if (!_godBuild)
			{
				return runtimeGodBuild;
			}
			return true;
		}
	}

	public static string EnableCheat => "Enable cheat by typing 'Cheat'";

	private IEnumerable<string> ZoneIDs()
	{
		List<SourceZone.Row> rows = EClass.sources.zones.rows;
		List<string> list = new List<string>();
		foreach (SourceZone.Row item in rows)
		{
			list.Add(item.id);
		}
		return list;
	}

	public void Init()
	{
		InitDebugCommands();
		EInput.disableKeyAxis = Application.isEditor;
	}

	public void QuickStart()
	{
		Game.Create("quick");
		Tutorial.debugSkip = EClass.debug.skipNerun;
		if (!startSetting.race.IsEmpty())
		{
			EClass.pc.ChangeRace(startSetting.race);
		}
		if (!startSetting.job.IsEmpty())
		{
			EClass.pc.ChangeJob(startSetting.job);
			EClass.player.RefreshDomain();
		}
		switch (startScene)
		{
		case StartScene.Zone:
		case StartScene.Home:
			EClass.game.world.date.hour = EClass.debug.startHour;
			break;
		case StartScene.Survival:
			EClass.game.idPrologue = 3;
			break;
		case StartScene.Home_Cave:
			EClass.game.idPrologue = 2;
			break;
		}
		EClass.game.StartNewGame();
		EClass.player.flags.OnEnableDebug();
		EClass.player.pref.lastIdTabAbility = 3;
		Zone homeZone = EClass.game.spatials.Find(EClass.game.Prologue.idStartZone);
		switch (startParty)
		{
		case StartParty.Farris:
			AddParty("farris");
			break;
		case StartParty.Full:
			AddParty("farris");
			AddParty("wescott");
			break;
		}
		int lv = startSetting.lv;
		if (allAbility)
		{
			foreach (SourceElement.Row row in EClass.sources.elements.rows)
			{
				if (row.category == "ability" && row.aliasRef != "mold" && !EClass.pc.HasElement(row.id))
				{
					if (!row.aliasRef.IsEmpty() && row.id > 10000)
					{
						_ = EClass.sources.elements.alias[row.aliasRef];
					}
					EClass.pc.elements.ModBase(row.id, lv).vPotential = 30;
				}
			}
		}
		if (allSkill)
		{
			foreach (SourceElement.Row row2 in EClass.sources.elements.rows)
			{
				if (row2.isSkill && !row2.tag.Contains("unused"))
				{
					EClass.pc.elements.ModBase(row2.id, 1);
				}
			}
		}
		EClass.pc.elements.ModBase(60, lv / 2);
		EClass.pc.elements.ModBase(61, lv / 2);
		EClass.pc.elements.ModBase(79, lv / 5);
		EClass.player.totalFeat = lv;
		EClass.pc.feat = 50;
		EClass.pc.SetLv(lv - 1);
		EClass.player.fame = EClass.pc.LV * 100;
		int idx = 0;
		switch (startLoadout)
		{
		case StartLoadout.AllItem:
			EClass.pc.ModCurrency(50, "plat");
			EClass.pc.ModCurrency(50, "money2");
			EClass.pc.EQ_CAT("weapon");
			EClass.pc.EQ_CAT((EScriptable.rnd(2) == 0) ? "weapon" : "shield");
			EClass.pc.EQ_CAT("torso");
			EClass.pc.EQ_CAT("arm");
			EClass.pc.EQ_CAT("ring");
			EClass.pc.AddCard(ThingGen.Create("chest2"));
			EClass.pc.AddCard(ThingGen.Create("torch_held"));
			AddHotbar("axe");
			AddHotbar("pickaxe");
			AddHotbar("wateringCan");
			AddHotbar("bow");
			AddHotbar("deed");
			AddAbility("SpellTeleport");
			AddAbility("SpellCatsEye");
			AddHotbar("map_big");
			break;
		case StartLoadout.FewItem:
		{
			if (startScene == StartScene.Survival)
			{
				AddHotbar("pickaxe").ChangeMaterial(0);
				break;
			}
			EClass.pc.body.AddBodyPart(46);
			EClass.pc.body.AddBodyPart(46);
			EClass.pc.body.AddBodyPart(46);
			EClass.player.ModKeyItem("license_adv");
			Thing thing = ThingGen.Create("backpack");
			thing.AddCard(ThingGen.Create("rp_food", -1, 10).SetNum(30));
			thing.AddCard(ThingGen.Create("rp_block", -1, 10).SetNum(30));
			for (int i = 0; i < 30; i++)
			{
				thing.AddCard(ThingGen.Create("rp_block", -1, 50));
			}
			EClass.pc.AddCard(thing);
			thing = ThingGen.Create("pouch");
			for (int j = 0; j < 30; j++)
			{
				CardBlueprint.Set(CardBlueprint.DebugEQ);
				Thing thing2 = ThingGen.CreateFromCategory("weapon", 214748364);
				thing2.elements.SetBase(653, 1);
				if (!(thing2.trait is TraitAmmo))
				{
					thing.AddCard(thing2);
				}
				CardBlueprint.Set(CardBlueprint.DebugEQ);
				thing2 = ThingGen.CreateFromCategory("armor", 214748364);
				thing2.elements.SetBase(653, 1);
				thing.AddCard(thing2);
			}
			EClass.pc.AddCard(thing);
			thing = ThingGen.Create("pouch");
			for (int k = 0; k < 5; k++)
			{
				Thing thing3 = ThingGen.Create("scrubber");
				thing3.elements.SetBase(770, k * 10 + 1);
				thing.AddCard(thing3);
			}
			for (int l = 0; l < 30; l++)
			{
				thing.AddCard(ThingGen.Create("mathammer", MATERIAL.GetRandomMaterial(100).alias)).SetNum(10);
			}
			thing.AddCard(ThingGen.Create("mathammer", 103)).SetNum(10);
			thing.AddCard(ThingGen.Create("mathammer", 102)).SetNum(10);
			thing.AddCard(ThingGen.Create("mathammer", 33)).SetNum(10);
			thing.AddCard(ThingGen.Create("mathammer", 18)).SetNum(10);
			thing.AddCard(ThingGen.Create("mathammer", 10)).SetNum(99);
			thing.AddCard(ThingGen.Create("mathammer", 31)).SetNum(10);
			thing.AddCard(ThingGen.Create("mathammer", 28)).SetNum(99);
			EClass.pc.AddCard(thing);
			thing = ThingGen.Create("pouch");
			for (int m = 0; m < 30; m++)
			{
				thing.AddCard(ThingGen.CreateFromCategory("ammo", EClass.pc.LV));
			}
			EClass.pc.AddCard(thing);
			thing = ThingGen.Create("coolerbox");
			for (int n = 0; n < 20; n++)
			{
				thing.AddCard(ThingGen.CreateFromCategory("foodstuff").SetNum(EScriptable.rnd(10) + 1));
			}
			EClass.pc.AddCard(thing);
			List<SourceChara.Row> list = EClass.sources.charas.map.Values.Where((SourceChara.Row a) => a._idRenderData == "chara").ToList();
			thing = ThingGen.Create("pouch");
			list = EClass.sources.charas.map.Values.Where((SourceChara.Row a) => a._idRenderData == "chara_L").ToList();
			for (int num = 0; num < 20; num++)
			{
				string id = list.RandomItem().id;
				Thing thing4 = ThingGen.Create("figure");
				thing4.MakeFigureFrom(id);
				thing.AddCard(thing4);
			}
			EClass.pc.AddCard(thing);
			thing = ThingGen.Create("pouch");
			list = EClass.sources.charas.map.Values.Where((SourceChara.Row a) => a._idRenderData == "chara").ToList();
			for (int num2 = 0; num2 < 20; num2++)
			{
				string id2 = list.RandomItem().id;
				Thing thing5 = ThingGen.Create("figure3");
				thing5.MakeFigureFrom(id2);
				thing.AddCard(thing5);
			}
			EClass.pc.AddCard(thing);
			thing.Dye("oak");
			thing = ThingGen.Create("pouch");
			list = EClass.sources.charas.map.Values.Where((SourceChara.Row a) => a._idRenderData == "chara_L").ToList();
			for (int num3 = 0; num3 < 20; num3++)
			{
				string id3 = list.RandomItem().id;
				Thing thing6 = ThingGen.Create("figure3");
				thing6.MakeFigureFrom(id3);
				thing.AddCard(thing6);
			}
			EClass.pc.AddCard(thing);
			thing.Dye("pine");
			thing = ThingGen.Create("pouch");
			thing.AddCard(ThingGen.Create("flour").SetNum(10));
			thing.AddCard(ThingGen.Create("wheat").SetNum(200));
			thing.AddCard(ThingGen.Create("rice_plant").SetNum(200));
			thing.AddCard(ThingGen.Create("noodle").SetNum(10));
			thing.AddCard(ThingGen.Create("rice").SetNum(10));
			thing.AddCard(ThingGen.Create("dough_cake").SetNum(10));
			thing.AddCard(ThingGen.Create("dough_bread").SetNum(10));
			thing.AddCard(ThingGen.Create("salt").SetNum(10));
			thing.AddCard(ThingGen.Create("sugar").SetNum(10));
			thing.AddCard(ThingGen.Create("honey").SetNum(10));
			thing.AddCard(ThingGen.Create("yeast").SetNum(10));
			thing.AddCard(ThingGen.Create("ketchup").SetNum(10));
			thing.AddCard(ThingGen.Create("butter").SetNum(10));
			thing.AddCard(ThingGen.Create("potion_empty").SetNum(10));
			thing.AddCard(ThingGen.Create("bucket_empty").SetNum(10));
			thing.AddCard(ThingGen.Create("battery"));
			EClass.pc.AddCard(thing);
			thing.Dye("saphire");
			thing = ThingGen.Create("pouch");
			thing.AddCard(ThingGen.Create("log").SetNum(99));
			thing.AddCard(ThingGen.Create("log").SetNum(99).ChangeMaterial("pine"));
			thing.AddCard(ThingGen.Create("ore").SetNum(99).ChangeMaterial("steel"));
			thing.AddCard(ThingGen.Create("ore").SetNum(99).ChangeMaterial("copper"));
			thing.AddCard(ThingGen.Create("ore_gem").SetNum(99).ChangeMaterial("gold"));
			thing.AddCard(ThingGen.Create("gem").SetNum(99).ChangeMaterial("rubinus"));
			thing.AddCard(ThingGen.Create("flower_white").SetNum(99));
			thing.AddCard(ThingGen.Create("bait").SetNum(10));
			EClass.pc.AddCard(thing);
			thing.Dye("rubinus");
			Thing thing7 = ThingGen.Create("quiver");
			thing7.AddCard(ThingGen.Create("bullet").SetNum(250));
			thing7.AddCard(ThingGen.Create("arrow").SetNum(250));
			thing7.AddCard(ThingGen.Create("bolt").SetNum(250));
			thing7.AddCard(ThingGen.Create("bullet_energy").SetNum(250));
			EClass.pc.body.GetEquippedThing(44).AddCard(thing7);
			thing = ThingGen.Create("backpack");
			for (int num4 = 0; num4 < 10; num4++)
			{
				thing.AddThing("book", lv);
				thing.AddThing("parchment");
				thing.AddThing("book_ancient");
				thing.AddCard(ThingGen.CreateRedBook("fox_dawn"));
				thing.AddCard(ThingGen.CreateRedBook("forgotten_gods_1"));
			}
			EClass.pc.AddCard(thing);
			thing.Dye("rubinus");
			thing = ThingGen.Create("backpack");
			foreach (SourceObj.Row row3 in EClass.sources.objs.rows)
			{
				if (row3.tag.Contains("seed"))
				{
					Thing c = TraitSeed.MakeSeed(row3).SetNum(10);
					thing.AddCard(c);
				}
			}
			EClass.pc.AddCard(thing);
			thing.Dye("silver");
			thing = ThingGen.Create("pouch");
			for (int num5 = 0; num5 < 30; num5++)
			{
				thing.AddThing((EScriptable.rnd(10) != 0) ? "potion" : "drink", lv).SetNum(99);
			}
			EClass.pc.AddCard(thing);
			thing.Dye("steel");
			thing = ThingGen.Create("pouch");
			for (int num6 = 0; num6 < 30; num6++)
			{
				thing.AddThing(ThingGen.CreateFromCategory("rod", lv));
			}
			EClass.pc.AddCard(thing);
			thing.Dye("steel");
			thing = ThingGen.Create("pouch");
			for (int num7 = 0; num7 < 30; num7++)
			{
				thing.AddThing("scroll", lv).SetNum(99);
			}
			EClass.pc.AddCard(thing);
			thing.Dye("steel");
			thing = ThingGen.Create("pouch");
			for (int num8 = 0; num8 < 40; num8++)
			{
				thing.AddThing("372", 100);
			}
			EClass.pc.AddCard(thing);
			thing.Dye("steel");
			Thing thing8 = EClass.pc.things.Find("purse");
			thing8.AddThing("casino_coin").SetNum(30000000);
			thing8.AddThing("medal").SetNum(1000);
			thing8.ModCurrency(500, "plat");
			thing8.ModCurrency(5000, "money3");
			EClass.pc.AddThing("record");
			EClass.pc.AddThing("deed").SetNum(5);
			EClass.pc.AddThing("book_story");
			EClass.pc.AddThing("book_story_home");
			EClass.pc.AddThing("book_tutorial");
			EClass.pc.AddThing("water").SetNum(20).SetBlessedState(BlessedState.Blessed);
			EClass.pc.AddThing("water").SetNum(20).SetBlessedState(BlessedState.Cursed);
			EClass.pc.AddThing("potion_empty").SetNum(20);
			EClass.pc.AddThing(ThingGen.CreateScroll(9004).SetNum(100));
			EClass.pc.AddThing(ThingGen.CreateScroll(9008).SetNum(100));
			EClass.pc.AddThing(ThingGen.CreateScroll(9001).SetNum(100));
			EClass.pc.AddThing(ThingGen.CreateScroll(9005).SetNum(100));
			EClass.pc.ModCurrency(10000000);
			EClass.pc.AddCard(ThingGen.CreateBlock(67, 1).SetNum(99));
			EClass.pc.AddCard(ThingGen.CreateFloor(41, 1).SetNum(99));
			Thing thing9 = ThingGen.Create("scroll_random").SetNum(10);
			thing9.refVal = 8220;
			EClass.pc.AddCard(thing9);
			EClass.pc.ModCurrency(50, "money2");
			AddHotbar("hoe");
			AddHotbar("shovel");
			AddHotbar("axe");
			AddHotbar("pickaxe");
			AddHotbar("wateringCan");
			AddHotbar("gun_assault");
			AddHotbar("hammer");
			AddHotbar("bow");
			break;
		}
		}
		EClass.pc.RestockEquip(onCreate: true);
		EClass.pc.stamina.value = EClass.pc.stamina.max;
		EClass.pc.mana.value = EClass.pc.mana.max;
		EClass.pc.hp = EClass.pc.MaxHP;
		if (EClass.debug.startScene == StartScene.Zone)
		{
			EClass._zone.ClaimZone(debug: true);
		}
		SoundManager.ignoreSounds = true;
		EClass.ui.ToggleInventory();
		SoundManager.ignoreSounds = true;
		EClass.ui.ToggleAbility();
		SoundManager.ignoreSounds = false;
		EClass.ui.layerFloat.GetLayer<LayerAbility>().windows[0].SetRect(EClass.core.refs.rects.abilityDebug);
		if (allRecipe)
		{
			AddAllRecipes();
		}
		foreach (Thing thing11 in EClass.pc.things)
		{
			thing11.isNew = false;
		}
		LayerInventory.SetDirtyAll();
		EClass.core.actionsNextFrame.Add(EClass.pc.RecalculateFOV);
		if (startScene == StartScene.Story_Test)
		{
			EClass._zone.ClaimZone(debug: true);
			EClass.Branch.AddMemeber(EClass._zone.AddCard(CharaGen.Create("loytel"), EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false)) as Chara);
			EClass.Branch.AddMemeber(EClass._zone.AddCard(CharaGen.Create("farris"), EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false)) as Chara);
			EClass.Branch.AddMemeber(EClass._zone.AddCard(CharaGen.Create("kettle"), EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false)) as Chara);
			EClass.Branch.AddMemeber(EClass._zone.AddCard(CharaGen.Create("quru"), EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false)) as Chara);
			EClass.Branch.AddMemeber(EClass._zone.AddCard(CharaGen.Create("corgon"), EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false)) as Chara);
			EClass.Branch.AddMemeber(EClass._zone.AddCard(CharaGen.Create("demitas"), EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false)) as Chara);
			EClass.game.quests.Add("greatDebt");
			EClass.game.quests.Add("farris_tulip");
			EClass.game.quests.Add("kettle_join");
			EClass.game.quests.Add("quru_morning");
			EClass.game.quests.Add("vernis_gold");
			EClass.game.quests.Add("quru_sing");
			EClass.game.quests.Add("quru_past1");
			EClass.game.quests.Add("quru_past2");
			EClass.game.quests.Add("pre_debt");
			EClass.game.quests.Add("exile_meet");
			EClass.game.quests.Add("exile_quru");
			EClass.game.quests.Add("exile_kettle");
			EClass.game.quests.Add("exile_whisper");
			EClass.game.quests.Add("exile_voice");
			EClass.game.quests.Add("into_darkness");
			EClass.game.quests.Add("demitas_spellwriter");
			EClass.game.quests.Add("negotiation_darkness");
			EClass.game.quests.Start("into_darkness", EClass.game.cards.globalCharas.Find("kettle"));
			EClass.game.quests.Get<QuestIntoDarkness>().phase = 6;
			EClass.player.ModKeyItem("potion_sorin", 1, msg: false);
			EClass.player.ModKeyItem("potion_farris", 1, msg: false);
		}
		static Thing AddAbility(string c_idAbility)
		{
			Thing thing10 = EClass.pc.AddThing(ThingGen.Create("catalyst"));
			thing10.c_idAbility = c_idAbility;
			return thing10;
		}
		Thing AddHotbar(string id4)
		{
			Thing thing10 = EClass.pc.AddThing(ThingGen.Create(id4));
			thing10.invX = idx;
			thing10.invY = 1;
			idx++;
			return thing10;
		}
		void AddParty(string id4)
		{
			Chara chara = CharaGen.Create(id4);
			chara.SetFaction(EClass.Home);
			chara.SetHomeZone(homeZone);
			if (chara.currentZone != EClass._zone)
			{
				EClass._zone.AddCard(chara, EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false));
			}
			EClass.pc.party.AddMemeber(chara);
		}
	}

	public void OnLoad()
	{
		if (allRecipe)
		{
			AddAllRecipes();
		}
	}

	public void AddAllRecipes()
	{
		foreach (RecipeSource item in RecipeManager.list)
		{
			if (!EClass.player.recipes.knownRecipes.ContainsKey(item.id))
			{
				EClass.player.recipes.knownRecipes.Add(item.id, 1);
			}
		}
	}

	public void SetStartStockpile(Thing container, int num = 100)
	{
		LittlePopper.skipPop = true;
		foreach (SourceMaterial.Row row in EClass.sources.materials.rows)
		{
			if (!(row.alias == "void") && (!randomResource || EScriptable.rnd(4) == 0))
			{
				row.CreateByProduct(container, num);
			}
		}
		foreach (SourceThing.Row row2 in EClass.sources.things.rows)
		{
			if ((row2.factory.IsEmpty() || !(row2.factory[0] == "x")) && !row2.isOrigin && row2.Category.tag.Contains("debug"))
			{
				Thing thing = ThingGen.Create(row2.id);
				if (thing.trait.CanStack)
				{
					thing.ModNum(num);
				}
				container.AddThing(thing);
			}
		}
		for (int i = 0; i < 10; i++)
		{
			container.AddThing(TraitSeed.MakeRandomSeed());
		}
		LittlePopper.skipPop = false;
	}

	public Thing GetOrCreateDebugContainer()
	{
		foreach (Thing thing2 in EClass._map.things)
		{
			if (thing2.c_altName == "DebugContainer")
			{
				return thing2;
			}
		}
		Thing thing = EClass._zone.AddThing("barrel", EClass.pc.pos).Thing;
		thing.ChangeMaterial("obsidian");
		thing.c_altName = "DebugContainer";
		thing.isNPCProperty = false;
		thing.SetPlaceState(PlaceState.installed);
		return thing;
	}

	public Thing GetDebugContainer()
	{
		foreach (Thing thing in EClass._map.things)
		{
			if (thing.c_altName == "DebugContainer")
			{
				return thing;
			}
		}
		return null;
	}

	public void EnableDebugResource()
	{
		AddAllRecipes();
		EClass.player.flags.OnEnableDebug();
		enable = true;
		if ((bool)WidgetHotbar.HotbarBuild)
		{
			WidgetHotbar.HotbarBuild.RebuildPage();
		}
		WidgetSystemIndicator.Refresh();
		Thing orCreateDebugContainer = GetOrCreateDebugContainer();
		SetStartStockpile(orCreateDebugContainer, numResource);
	}

	public void SpawnCheatContainer()
	{
	}

	public void UpdateAlways()
	{
		if (!EClass.debug.enable || (bool)EClass.ui.GetLayer<LayerConsole>())
		{
			return;
		}
		if (Input.GetKeyDown(KeyCode.B))
		{
			UIButton.TryShowTip();
		}
		if (Input.GetKeyDown(KeyCode.P))
		{
			Steam.GetAchievement(ID_Achievement.LOMIAS);
		}
		if (Input.GetKeyDown(KeyCode.F11))
		{
			if (Application.isEditor)
			{
				EClass.core.SetLang((Lang.langCode == "EN") ? "JP" : "EN");
			}
			else
			{
				EClass.sources.ImportSourceTexts();
			}
			NewsList.dict = null;
			BookList.dict = null;
			BottleMessageList.list = null;
		}
		if (EClass.core.IsGameStarted)
		{
			if (Input.GetKeyDown(KeyCode.U))
			{
				Vector3 offset = EClass.screen.tileMap.rendererInnerBlock.offset;
				Msg.SayRaw(offset.ToString() ?? "");
				EClass.screen.tileMap.rendererInnerBlock.offset = Vector3.zero;
			}
			if (Input.GetKeyDown(KeyCode.I))
			{
				Vector3 offset = EClass.screen.tileMap.rendererInnerBlock.offset;
				Msg.SayRaw(offset.ToString() ?? "");
				EClass.screen.tileMap.rendererInnerBlock.offset = new Vector3(0f, 0.54f, -0.5f);
			}
		}
	}

	public void ValidateData()
	{
		if (EClass.core.IsGameStarted)
		{
			EClass._map.Stocked.Validate();
			EClass._map.Roaming.Validate();
			EClass._map.Installed.Validate();
		}
	}

	public void UpdateInput()
	{
		if (!debugInput || EInput.isInputFieldActive || (bool)EClass.ui.GetLayer<LayerConsole>())
		{
			return;
		}
		bool key = Input.GetKey(KeyCode.LeftShift);
		bool key2 = Input.GetKey(KeyCode.LeftAlt);
		bool key3 = Input.GetKey(KeyCode.LeftControl);
		TraitStairs traitStairs = null;
		if (Input.GetKeyDown(KeyCode.KeypadPlus) || (EInput.isShiftDown && Input.GetKeyDown(KeyCode.Period)))
		{
			TraitStairsLocked traitStairsLocked = EClass._map.FindThing<TraitStairsLocked>();
			if (traitStairsLocked != null && EClass._zone.CanUnlockExit)
			{
				traitStairsLocked.OnUse(EClass.pc);
			}
		}
		if (Input.GetKeyDown(KeyCode.KeypadPlus) || (EInput.isShiftDown && Input.GetKeyDown(KeyCode.Period)))
		{
			traitStairs = EClass._map.FindThing<TraitStairsDown>();
		}
		if (Input.GetKeyDown(KeyCode.KeypadMinus) || (EInput.isShiftDown && Input.GetKeyDown(KeyCode.Comma)))
		{
			traitStairs = EClass._map.FindThing<TraitStairsUp>();
		}
		traitStairs?.MoveZone();
		if (EInput.action == EAction.ShowGrid)
		{
			EClass.ui.Find("_Guide").ToggleActive();
		}
		if (Input.GetKey(KeyCode.N))
		{
			if (key)
			{
				SoundManager.current.sourceBGM.pitch = 10f;
			}
			if (key3)
			{
				SoundManager.current.sourceBGM.time = SoundManager.current.currentBGM.length - 10f;
			}
		}
		else if (Input.GetKeyUp(KeyCode.N))
		{
			SoundManager.current.sourceBGM.pitch = 1f;
		}
		if (EClass.scene.actionMode.IsBuildMode)
		{
			string text = "festival";
			if (Input.GetKeyDown(KeyCode.F1))
			{
				EClass.ui.AddLayer<LayerDebug>();
			}
			if (Input.GetKeyDown(KeyCode.F2))
			{
				Zone.forceRegenerate = true;
				EClass.scene.actionMode.Deactivate();
				EClass.scene.Init(Scene.Mode.Zone);
				ActionMode.Inspect.Activate();
				SE.MoveZone();
			}
			if (Input.GetKeyDown(KeyCode.F4))
			{
				if (!MapSubset.Exist(text))
				{
					SE.Beep();
					return;
				}
				Zone.forceRegenerate = true;
				Zone.forceSubset = text;
				EClass.scene.actionMode.Deactivate();
				EClass.scene.Init(Scene.Mode.Zone);
				ActionMode.Inspect.Activate();
				SE.MoveZone();
				EClass.ui.Say("Loaded Subset");
			}
			if (Input.GetKeyDown(KeyCode.F5))
			{
				MapSubset.Save(text);
				SE.WriteJournal();
				EClass.ui.Say("Exported Subset");
			}
			return;
		}
		if (Input.GetKeyDown(KeyCode.F1))
		{
			EClass.ui.AddLayer<LayerDebug>();
			Debug.Log(EClass._zone);
			Debug.Log(EClass._zone.id + "/" + EClass._zone.parent);
			Debug.Log(EClass._zone.RegionPos);
		}
		if (Input.GetKeyDown(KeyCode.F2))
		{
			EClass._zone.development += 10;
			EClass._zone.development *= EClass._zone.development;
			Chara targetChara = EClass.scene.mouseTarget.TargetChara;
			if (targetChara != null)
			{
				EClass.pc.Pick(targetChara.MakeGene(DNA.Type.Superior));
			}
			if (EClass.game.quests.Get<QuestDebt>() == null)
			{
				Chara chara = CharaGen.Create("loytel");
				EClass._zone.AddCard(chara, EClass.pc.pos);
				chara.SetGlobal();
				Quest q = EClass.game.quests.Add("debt", "loytel");
				EClass.game.quests.Start(q);
				EClass.pc.party.RemoveMember(chara);
				Hostility hostility = (chara.c_originalHostility = Hostility.Ally);
				chara.hostility = hostility;
			}
			return;
		}
		if (Input.GetKeyDown(KeyCode.F3))
		{
			for (int i = 0; i < 10; i++)
			{
				Thing thing = ThingGen.Create("egg_fertilized");
				thing.TryMakeRandomItem(40);
				thing.SetEncLv(200);
				EClass.pc.Pick(thing);
			}
			foreach (Chara deadChara in EClass._map.deadCharas)
			{
				Debug.Log(deadChara);
			}
			EClass.core.steam.CheckUpdate();
			EClass.player.flags.loytelMartLv++;
			Msg.Say("loytelmart:" + EClass.player.flags.loytelMartLv);
			Guild.Fighter.relation.rank = 20;
			Guild.Mage.relation.rank = 20;
			Guild.Thief.relation.rank = 20;
			Guild.Merchant.relation.rank = 20;
			if (EClass.Branch != null)
			{
				EClass.Branch.ModExp(EClass.Branch.GetNextExp());
			}
			foreach (Chara item in EClass._map.charas.ToList())
			{
				item.AddExp(item.ExpToNext);
				item.Vomit();
			}
			EClass.pc.PlayEffect("boost");
			EClass.pc.PlaySound("boost");
			EClass.pc.elements.SetBase(306, 100);
			EClass.pc.elements.SetBase(85, 100);
			EClass.pc.feat += 10;
			EClass.player.totalFeat += 10;
			return;
		}
		if (Input.GetKeyDown(KeyCode.F4))
		{
			LayerDrama.Activate("sorin", "sorin", "quest_nevernight1");
			return;
		}
		if (Input.GetKeyDown(KeyCode.F5))
		{
			string text2 = (Input.GetKey(KeyCode.LeftControl) ? "quick3" : (Input.GetKey(KeyCode.LeftShift) ? "quick2" : "quick"));
			if (text2 != Game.id)
			{
				IO.DeleteDirectory(CorePath.RootSave + text2);
				IO.CopyAll(CorePath.RootSave + Game.id, CorePath.RootSave + text2);
				Game.id = text2;
			}
			EClass.game.isCloud = false;
			EClass.game.Save();
		}
		if (Input.GetKeyDown(KeyCode.F6))
		{
			EClass.core.WaitForEndOfFrame(delegate
			{
				string id = (Input.GetKey(KeyCode.LeftControl) ? "quick3" : (Input.GetKey(KeyCode.LeftShift) ? "quick2" : "quick"));
				EClass.scene.Init(Scene.Mode.None);
				Game.Load(id, cloud: false);
			});
		}
		if (Input.GetKeyDown(KeyCode.F7))
		{
			EClass.pc.PlayEffect("punishment");
			EClass.pc.elements.ModBase(79, key ? (-10) : 10);
		}
		if (Input.GetKeyDown(KeyCode.F8))
		{
			SE.Click();
			EnableDebugResource();
			runtimeGodBuild = true;
			WidgetMenuPanel.OnChangeMode();
			EClass.player.hotbars.ResetHotbar(2);
		}
		if (key3)
		{
			if (Input.GetKeyDown(KeyCode.F9))
			{
				indexResolution++;
				if (indexResolution >= resolutions.Count)
				{
					indexResolution = 0;
				}
				int[] array = resolutions[indexResolution];
				int width = array[0];
				int height = array[1];
				Screen.SetResolution(width, height, key);
				WidgetFeed.Instance?.Nerun(width + "/" + height);
			}
			if (Input.GetKeyDown(KeyCode.F10))
			{
				int width2 = Screen.width;
				int height2 = width2 / 16 * 9;
				Screen.SetResolution(width2, height2, key);
				WidgetFeed.Instance?.Nerun(width2 + "/" + height2);
			}
		}
		else
		{
			if (Input.GetKeyDown(KeyCode.F9))
			{
				for (int num = 0; num < 8; num++)
				{
					EClass.world.date.AdvanceHour();
				}
			}
			if (Input.GetKey(KeyCode.F9))
			{
				EClass.scene.paused = false;
				for (int num2 = 0; num2 < advanceMin; num2++)
				{
					EClass.game.updater.FixedUpdate();
				}
				EClass.game.world.date.AdvanceMin(advanceMin);
			}
			if (Input.GetKeyDown(KeyCode.F10))
			{
				switch (EScriptable.rnd(5))
				{
				case 0:
					EClass.world.weather.SetCondition(Weather.Condition.Rain);
					break;
				case 1:
					EClass.world.weather.SetCondition(Weather.Condition.Snow);
					break;
				case 2:
					EClass.world.weather.SetCondition(Weather.Condition.Ether);
					break;
				default:
					EClass.world.weather.SetCondition(Weather.Condition.Fine);
					break;
				}
			}
		}
		if (Input.GetKeyDown(KeyCode.N) && !EInput.isShiftDown && !EInput.isCtrlDown)
		{
			EClass.Sound.NextBGM();
		}
		if (Input.GetKeyDown(KeyCode.Tab))
		{
			if (key)
			{
				EClass.ui.AddLayer<LayerConsole>();
			}
			else
			{
				EClass.ui.widgets.Toggle("Debug");
			}
		}
		Point hitPoint = Scene.HitPoint;
		if (!hitPoint.IsValid || EClass.ui.IsActive)
		{
			return;
		}
		if (hitPoint.detail != null)
		{
			_ = hitPoint.area;
		}
		if (hitPoint.detail?.things == null)
		{
			new List<Thing>();
		}
		if (hitPoint.detail?.charas == null)
		{
			new List<Chara>();
		}
		List<Card> list = hitPoint.ListCards();
		if (Input.GetMouseButtonDown(2))
		{
			if (EClass.core.releaseMode != ReleaseMode.Public)
			{
				if (key)
				{
					EClass._zone.SpawnMob(hitPoint);
				}
				else if (key3)
				{
					EClass._zone.SpawnMob(hitPoint);
				}
				else if (key2)
				{
					EClass._zone.SpawnMob(hitPoint);
				}
			}
			return;
		}
		if (key2)
		{
			if (Input.GetMouseButtonDown(0))
			{
				foreach (Card item2 in list)
				{
					Debug.Log(item2.Name + "/" + item2.dir + "/" + item2.flipX + "/" + item2.angle);
				}
			}
			if (Input.GetMouseButtonDown(1))
			{
				if (key)
				{
					EClass._map.charas.ForeachReverse(delegate(Chara c)
					{
						if (c.IsHostile(EClass.pc))
						{
							c.DamageHP(999999999L, AttackSource.Finish, EClass.pc);
						}
					});
				}
				else if (hitPoint.detail != null)
				{
					for (int num3 = hitPoint.detail.charas.Count - 1; num3 >= 0; num3--)
					{
						hitPoint.detail.charas[num3].DamageHP(999999999L, AttackSource.Finish, EClass.pc);
					}
				}
				EInput.Consume();
			}
		}
		if (Input.GetKeyDown(KeyCode.Delete))
		{
			if (Input.GetKey(KeyCode.RightControl))
			{
				return;
			}
			if (key)
			{
				foreach (Card item3 in EClass._map.Roaming.all)
				{
					EClass._zone.RemoveCard(item3);
				}
			}
			else if (hitPoint.detail != null)
			{
				for (int num4 = hitPoint.detail.things.Count - 1; num4 >= 0; num4--)
				{
					hitPoint.detail.things[num4].Destroy();
				}
				if (hitPoint.detail != null)
				{
					for (int num5 = hitPoint.detail.charas.Count - 1; num5 >= 0; num5--)
					{
						hitPoint.detail.charas[num5].Destroy();
					}
				}
			}
		}
		if (Input.GetKeyDown(KeyCode.End) && hitPoint.detail != null)
		{
			for (int num6 = hitPoint.detail.things.Count - 1; num6 >= 0; num6--)
			{
				Thing thing2 = hitPoint.detail.things[num6];
				Debug.Log(thing2.id + "/" + thing2.Pref.height + "/" + thing2.trait?.ToString() + "/" + thing2.source.tileType.CanStack + "/" + thing2.source.tileType?.ToString() + "/" + thing2.isSynced + "/" + RenderObject.syncList.Contains(thing2.renderer));
			}
		}
		if (!Application.isEditor)
		{
			return;
		}
		switch (debugHotkeys)
		{
		case DebugHotkey.Anime:
		{
			int num7 = -1;
			if (Input.GetKeyDown(KeyCode.Alpha0))
			{
				num7 = 0;
			}
			if (Input.GetKeyDown(KeyCode.Alpha1))
			{
				num7 = 1;
			}
			if (Input.GetKeyDown(KeyCode.Alpha2))
			{
				num7 = 2;
			}
			if (Input.GetKeyDown(KeyCode.Alpha3))
			{
				num7 = 3;
			}
			if (Input.GetKeyDown(KeyCode.Alpha4))
			{
				num7 = 4;
			}
			if (Input.GetKeyDown(KeyCode.Alpha5))
			{
				num7 = 5;
			}
			if (Input.GetKeyDown(KeyCode.Alpha6))
			{
				num7 = 6;
			}
			if (Input.GetKeyDown(KeyCode.Alpha7))
			{
				num7 = 7;
			}
			if (Input.GetKeyDown(KeyCode.Alpha8))
			{
				num7 = 8;
			}
			if (Input.GetKeyDown(KeyCode.Alpha9))
			{
				num7 = 9;
			}
			if (num7 == -1)
			{
				break;
			}
			foreach (Card item4 in hitPoint.ListCards())
			{
				item4.renderer.PlayAnime(num7.ToEnum<AnimeID>());
			}
			Debug.Log(num7.ToEnum<AnimeID>());
			break;
		}
		case DebugHotkey.Block:
			if (Input.GetKeyDown(KeyCode.Alpha1))
			{
				EClass._map.SetLiquid(hitPoint.x, hitPoint.z, 1, 9);
			}
			if (Input.GetKeyDown(KeyCode.Alpha2))
			{
				EClass._map.SetLiquid(hitPoint.x, hitPoint.z, 2, 9);
			}
			break;
		case DebugHotkey.Item:
			if (Input.GetKeyDown(KeyCode.Alpha1))
			{
				Thing thing3 = ThingGen.Create("stairsDown_cave");
				EClass._zone.AddCard(thing3, EClass.pc.pos);
				thing3.SetPlaceState(PlaceState.installed);
			}
			if (Input.GetKeyDown(KeyCode.Alpha2))
			{
				Thing thing4 = ThingGen.Create("stairs");
				EClass._zone.AddCard(thing4, EClass.pc.pos);
				thing4.SetPlaceState(PlaceState.installed);
			}
			if (Input.GetKeyDown(KeyCode.Alpha3))
			{
				Thing thing5 = ThingGen.Create("sign");
				EClass._zone.AddCard(thing5, hitPoint);
				thing5.SetPlaceState(PlaceState.installed);
			}
			if (Input.GetKeyDown(KeyCode.Alpha4))
			{
				Thing thing6 = ThingGen.Create("sign2");
				EClass._zone.AddCard(thing6, hitPoint);
				thing6.SetPlaceState(PlaceState.installed);
			}
			if (Input.GetKeyDown(KeyCode.Alpha5))
			{
				Thing thing7 = ThingGen.Create("well");
				EClass._zone.AddCard(thing7, hitPoint);
				thing7.SetPlaceState(PlaceState.installed);
			}
			if (Input.GetKeyDown(KeyCode.Alpha6))
			{
				Thing thing8 = ThingGen.Create("altar");
				EClass._zone.AddCard(thing8, hitPoint);
				thing8.SetPlaceState(PlaceState.installed);
			}
			if (Input.GetKeyDown(KeyCode.Alpha7))
			{
				Thing t = ThingGen.Create("torch");
				EClass._zone.AddCard(t, hitPoint);
			}
			if (Input.GetKeyDown(KeyCode.Alpha8))
			{
				Thing t2 = ThingGen.Create("street_lamp");
				EClass._zone.AddCard(t2, hitPoint);
			}
			if (Input.GetKeyDown(KeyCode.Alpha9))
			{
				Thing t3 = ThingGen.Create("statue_elin");
				EClass._zone.AddCard(t3, hitPoint);
			}
			if (Input.GetKeyDown(KeyCode.Alpha0))
			{
				Thing t4 = ThingGen.TestCreate();
				EClass._zone.AddCard(t4, hitPoint);
			}
			if (key && Input.GetKeyDown(KeyCode.Alpha1))
			{
				Chara t5 = CharaGen.Create("korgon");
				EClass._zone.AddCard(t5, hitPoint);
			}
			break;
		case DebugHotkey.Decal:
			if (Input.GetKeyDown(KeyCode.Alpha1))
			{
				EClass._map.AddDecal(hitPoint.x, hitPoint.z, EClass.pc.material.decal);
			}
			if (!Input.GetKeyDown(KeyCode.Alpha2))
			{
			}
			break;
		case DebugHotkey.Test:
			if (Input.GetKeyDown(KeyCode.Alpha1))
			{
				QualitySettings.vSyncCount = 0;
				Application.targetFrameRate = 60;
			}
			if (Input.GetKeyDown(KeyCode.Alpha2))
			{
				QualitySettings.vSyncCount = 0;
				Application.targetFrameRate = 20;
			}
			if (Input.GetKeyDown(KeyCode.Alpha3))
			{
				QualitySettings.vSyncCount = 0;
				Application.targetFrameRate = 30;
			}
			if (Input.GetKeyDown(KeyCode.Alpha4))
			{
				QualitySettings.vSyncCount = 0;
				Application.targetFrameRate = 40;
			}
			break;
		}
		Card card = (Card)(((object)hitPoint.FirstChara) ?? ((object)hitPoint.FirstThing));
		if (card == null)
		{
			return;
		}
		CharaActorPCC charaActorPCC = (card.renderer.actor as CharaActor) as CharaActorPCC;
		if ((bool)charaActorPCC)
		{
			if (Input.GetKeyDown(KeyCode.Keypad0))
			{
				charaActorPCC.NextFrame();
				charaActorPCC.RefreshSprite();
			}
			if (Input.GetKeyDown(KeyCode.Keypad1))
			{
				charaActorPCC.NextDir();
				card.angle = charaActorPCC.provider.angle;
				charaActorPCC.RefreshSprite();
			}
			if (Input.GetKeyDown(KeyCode.Keypad2))
			{
				charaActorPCC.pcc.data.Randomize();
				charaActorPCC.provider.Rebuild();
			}
		}
		if (Input.GetKeyDown(KeyCode.Keypad4))
		{
			lastEmo = lastEmo.NextEnum();
			card.ShowEmo();
			card.ShowEmo(lastEmo);
		}
		if (Input.GetKeyDown(KeyCode.Keypad5))
		{
			card.ShowEmo();
			card.ShowEmo(lastEmo);
		}
		if (Input.GetKeyDown(KeyCode.Keypad7))
		{
			lastAnime = lastAnime.NextEnum();
			card.renderer.PlayAnime(lastAnime);
		}
		if (Input.GetKeyDown(KeyCode.Keypad8))
		{
			card.renderer.PlayAnime(lastAnime);
			animeDest = card;
		}
		if (Input.GetKeyDown(KeyCode.Keypad9))
		{
			card.renderer.PlayAnime(AnimeID.Attack, animeDest);
		}
	}

	public void InitDebugCommands()
	{
		commands.Clear();
		int cat = 0;
		Add(cat, "Save Widgets", delegate
		{
			EClass.ui.widgets.Save();
		});
		Add(cat, "Save Widgets(Dialog)", delegate
		{
			EClass.ui.widgets.DialogSave();
		});
		Add(cat, "Export Zone", delegate
		{
			EClass._zone.Export();
		});
		Add(cat, "Export Zone(Dialog)", delegate
		{
			EClass._zone.ExportDialog();
		});
		Add(0, "Import Zone(Dialog)", delegate
		{
			EClass._zone.ImportDialog();
		});
		Add(cat, "Validate Backer Contents", delegate
		{
			foreach (SourceBacker.Row row2 in EClass.sources.backers.rows)
			{
				if (row2.valid)
				{
					switch (row2.type)
					{
					case 1:
						if (!EClass.sources.things.map.ContainsKey(row2.loot))
						{
							Debug.Log(row2.id + "/remain/" + row2.Name + "/" + row2.loot);
						}
						break;
					case 4:
						if (!EClass.sources.charas.map.ContainsKey(row2.chara))
						{
							Debug.Log(row2.id + "/pet/" + row2.Name + "/" + row2.chara);
						}
						break;
					case 6:
						if (!EClass.sources.religions.map.ContainsKey(row2.deity.ToLowerInvariant()))
						{
							Debug.Log(row2.id + "/" + row2.Name + "/follower/" + row2.deity);
						}
						break;
					}
				}
			}
		});
		Add(cat, "Edit PCC", delegate
		{
			EClass.ui.AddLayer<LayerEditPCC>("LayerPCC/LayerEditPCC").Activate(EClass.pc, UIPCC.Mode.Full);
		});
		Add(cat, "COM_Teleport", COM_Teleport);
		Add(cat, "LOG_Spatials", LOG_Spatials);
		Add(cat, "Play Start Drama", COM_PlayStartDrama);
		Add(cat, "Fix Floating Items", delegate
		{
			foreach (Thing thing in EClass._map.things)
			{
				if (thing.Pref.Float)
				{
					thing.isFloating = true;
				}
			}
		});
		cat = 1;
		Add(cat, "Add Conditions", delegate
		{
			if (EScriptable.rnd(2) == 0)
			{
				EClass.pc.AddCondition<ConWet>();
			}
			else
			{
				EClass.pc.AddCondition<ConSuffocation>();
			}
			if (EScriptable.rnd(2) == 0)
			{
				EClass.pc.AddCondition<ConPoison>();
			}
			else
			{
				EClass.pc.AddCondition<ConDisease>();
			}
		});
		cat = 2;
		Add(cat, "Max Construction", COM_MaxConstruction);
		Add(cat, "Add Reserves", delegate
		{
			EClass.Home.AddReserve(CharaGen.Create("merc_archer"));
			EClass.Home.AddReserve(CharaGen.Create("healer"));
			EClass.Home.AddReserve(CharaGen.Create("bartender"));
			EClass.Home.AddReserve(CharaGen.Create("merchant"));
			EClass.Home.AddReserve(CharaGen.CreateFromFilter("c_wilds"));
			EClass.Home.AddReserve(CharaGen.CreateFromFilter("c_wilds"));
			EClass.Home.AddReserve(CharaGen.CreateFromFilter("c_wilds"));
		});
		Add(cat, "Add Recruits", delegate
		{
			if (EClass.Branch != null)
			{
				EClass.Branch.AddRecruit(CharaGen.Create("merc_archer"));
				EClass.Branch.AddRecruit(CharaGen.Create("healer"));
				EClass.Branch.AddRecruit(CharaGen.Create("bartender"));
				EClass.Branch.AddRecruit(CharaGen.Create("merchant"));
				EClass.Branch.AddRecruit(CharaGen.CreateFromFilter("c_wilds"));
				EClass.Branch.AddRecruit(CharaGen.CreateFromFilter("c_wilds"));
				EClass.Branch.AddRecruit(CharaGen.CreateFromFilter("c_wilds"));
			}
		});
		Add(cat, "Add Resources", delegate
		{
			if (EClass.Branch != null)
			{
				EClass.Branch.resources.food.Mod(100);
				EClass.Branch.resources.knowledge.Mod(100);
			}
		});
		Add(cat, "Remove Influence", delegate
		{
			EClass._zone.influence = 0;
		});
		Add(cat, "Reroll Hobbies", delegate
		{
			foreach (Chara chara in EClass._map.charas)
			{
				chara.RerollHobby();
			}
		});
		Add(cat, "Test_Siege", Test_Siege);
		Add(cat, "Test_SiegeGuard", Test_SiegeGuard);
		Add(cat, "Log_BranchMembers", delegate
		{
			if (EClass._zone.IsPCFaction)
			{
				Debug.Log(EClass.Branch.members.Count);
				foreach (Chara member in EClass.Branch.members)
				{
					EClass.debug.Log(member);
				}
			}
		});
		cat = 3;
		Add(cat, "Weather.Fine", delegate
		{
			EClass.world.weather.SetCondition(Weather.Condition.Fine);
		});
		Add(cat, "Weather.Blossom", delegate
		{
			EClass.world.weather.SetCondition(Weather.Condition.Blossom);
		});
		Add(cat, "Weather.Random", delegate
		{
			EClass.world.weather.SetRandomCondition();
		});
		Add(cat, "Weather.Ether+50", delegate
		{
			EClass.world.ModEther(50);
			Debug.Log(EClass.world.ether + "/" + EClass.world.weather.CurrentCondition);
		});
		Add(cat, "Season.Next", delegate
		{
			EClass.world.season.Next();
		});
		Add(cat, "Unreveal Map", delegate
		{
			EClass._map.ForeachCell(delegate(Cell c)
			{
				c.isSeen = false;
			});
			WidgetMinimap.Instance.Reload();
		});
		Add(cat, "Test_GodTalk", Test_GodTalk);
		Add(cat, "Test_Filter", Test_Filter);
		Add(cat, "Test_Grow", Test_Grow);
		Add(cat, "Turn On All Lights", delegate
		{
			foreach (Thing thing2 in EClass._map.things)
			{
				if (thing2.trait.IsLighting)
				{
					thing2.trait.Toggle(on: true);
				}
			}
		});
		Add(cat, "Reset All Custom Lights", delegate
		{
			foreach (Thing thing3 in EClass._map.things)
			{
				thing3.c_lightColor = 0;
				thing3.RecalculateFOV();
			}
		});
		Add(cat, "Reset All obj materials", delegate
		{
			EClass._map.ForeachCell(delegate(Cell c)
			{
				if (c.HasObj)
				{
					c.objMat = c.sourceObj.DefaultMaterial.id;
				}
			});
		});
		Add(cat, "Reset Certain obj materials", delegate
		{
			EClass._map.ForeachCell(delegate(Cell c)
			{
				if (c.HasObj && c.obj == 79)
				{
					c.objMat = c.sourceObj.DefaultMaterial.id;
				}
			});
		});
		Add(cat, "Fix Floors under Blocks", delegate
		{
			EClass._map.ForeachCell(delegate(Cell c)
			{
				if (c.HasFullBlock)
				{
					SourceBlock.Row sourceBlock = c.sourceBlock;
					SourceFloor.Row row = EClass.sources.floors.alias[sourceBlock.autoFloor];
					EClass._map.SetFloor(c.x, c.z, row.DefaultMaterial.id, row.id);
				}
			});
		});
		Add(cat, "Bless Inventory", delegate
		{
			EClass.pc.things.Foreach(delegate(Thing t)
			{
				t.SetBlessedState(BlessedState.Blessed);
			});
		});
		Add(cat, "Curse Inventory", delegate
		{
			EClass.pc.things.Foreach(delegate(Thing t)
			{
				t.SetBlessedState(BlessedState.Cursed);
			});
		});
		Add(cat, "List Global Charas", delegate
		{
			foreach (KeyValuePair<int, Chara> globalChara in EClass.game.cards.globalCharas)
			{
				Debug.Log(globalChara.Key + "/" + globalChara.Value.Name + "/" + ((globalChara.Value.currentZone == null) ? "NULL" : globalChara.Value.currentZone.Name) + "/" + globalChara.Value.faction?.ToString() + "/" + globalChara.Value.homeBranch);
			}
		});
		Add(cat, "List Global Charas In Zone", delegate
		{
			foreach (KeyValuePair<int, Chara> globalChara2 in EClass.game.cards.globalCharas)
			{
				if (globalChara2.Value.currentZone == EClass._zone)
				{
					Debug.Log(globalChara2.Key + "/" + globalChara2.Value);
				}
			}
		});
		Add(cat, "List Citizen", delegate
		{
			foreach (KeyValuePair<int, string> p in EClass._zone.dictCitizen)
			{
				Debug.Log(p.Value);
				Debug.Log(EClass._map.charas.Find((Chara c) => c.uid == p.Key));
				Debug.Log(EClass._map.deadCharas.Find((Chara c) => c.uid == p.Key));
			}
		});
		void Add(int cat2, string id, Action action)
		{
			DebugCommand item = new DebugCommand
			{
				name = id,
				action = action,
				cat = cat2
			};
			commands.Add(item);
		}
	}

	public void Test_Grow()
	{
		EClass._map.ForeachCell(delegate(Cell c)
		{
			if (c.sourceObj.HasGrowth)
			{
				c.TryGrow();
			}
		});
		foreach (Thing item in EClass._map.things.Copy())
		{
			if (item.trait is TraitSeed traitSeed)
			{
				traitSeed.TrySprout(force: true);
			}
		}
	}

	public void Test_GodTalk()
	{
		foreach (Religion value in EClass.game.religions.dictAll.Values)
		{
			value.Talk("test");
		}
	}

	public void COM_Teleport()
	{
		for (int i = 0; i < 10000; i++)
		{
			Point point = EClass.pc.pos.Copy();
			point.x += EScriptable.rnd(60) - EScriptable.rnd(60);
			point.z += EScriptable.rnd(60) - EScriptable.rnd(60);
			if (point.IsValid && !point.cell.blocked && point.HasFloor)
			{
				EClass.pc.Teleport(point);
				break;
			}
		}
	}

	public void COM_PlayStartDrama()
	{
		EClass.ui.CloseLayers();
		EClass.game.world.date.hour = 2;
		EClass.scene.screenElin.RefreshAll();
		LayerDrama.ActivateMain("mono", "1-2");
	}

	public void Test_Filter()
	{
		bilinear = !bilinear;
		MeshPass[] passes = EClass.scene.passes;
		for (int i = 0; i < passes.Length; i++)
		{
			passes[i].mat.GetTexture("_MainTex").filterMode = (bilinear ? FilterMode.Bilinear : FilterMode.Point);
		}
	}

	public void LOG_Spatials()
	{
		foreach (Spatial child in EClass.world.region.children)
		{
			Debug.Log(child.uid + "/" + child.Name + "/" + child.mainFaction.name + "/" + (child == EClass.player.zone));
		}
	}

	public void Test_SiegeGuard()
	{
		if (EClass._zone.events.GetEvent<ZoneEventSiegeGuard>() == null)
		{
			EClass._zone.events.Add(new ZoneEventSiegeGuard());
		}
		else
		{
			EClass._zone.events.Remove<ZoneEventSiegeGuard>();
		}
	}

	public void Test_Siege()
	{
		if (EClass._zone.events.GetEvent<ZoneEventSiege>() == null)
		{
			EClass._zone.events.Add(new ZoneEventSiege());
		}
		else
		{
			EClass._zone.events.Remove<ZoneEventSiege>();
		}
	}

	public void COM_MaxConstruction()
	{
		if (EClass.pc.homeBranch != null)
		{
			EClass.pc.homeBranch.owner.elements.ModBase(2003, 50);
		}
	}

	public static bool CheatEnabled()
	{
		if (!EClass.debug.enable)
		{
			return EClass.game.config.cheat;
		}
		return true;
	}

	[ConsoleCommand("")]
	public static string Cheat()
	{
		EClass.game.config.cheat = true;
		return "Cheat Enabled";
	}

	[ConsoleCommand("")]
	public static string Reset_LoytelDebt()
	{
		QuestDebt questDebt = EClass.game.quests.Get<QuestDebt>();
		if (questDebt == null)
		{
			return "Quest Status Not Valid.";
		}
		questDebt.stage = 0;
		questDebt.paid = false;
		questDebt.gaveBill = false;
		EClass.player.debt = 20000000;
		Thing thing = ThingGen.Create("856");
		thing.refVal = 109;
		EClass.pc.Pick(thing);
		return "Quest Reset!";
	}

	[ConsoleCommand("")]
	public static string Fix_Awning()
	{
		foreach (Thing thing in EClass._map.things)
		{
			if (thing.id == "ash3")
			{
				thing.id = "awning ";
				thing.source = EClass.sources.things.map[thing.id];
				thing._CreateRenderer();
			}
		}
		return "Fixed!";
	}

	[ConsoleCommand("")]
	public static string Fix_RemoveDuplicateUnique()
	{
		if (EClass.Branch == null)
		{
			return "No Branch";
		}
		EClass.Branch.members.ForeachReverse(delegate(Chara c)
		{
			if ((c.id == "kettle" || c.id == "quru") && EClass.Branch.members.Where((Chara chara) => chara.id == c.id).Count() >= 2)
			{
				EClass.Branch.RemoveMemeber(c);
				c.Destroy();
			}
		});
		return "Fixed!";
	}

	[ConsoleCommand("")]
	public static string Fix_EtherDisease()
	{
		EClass.pc.ModCorruption(-100000);
		Chara chara = CharaGen.Create("chara");
		chara.ChangeRace(EClass.pc.race.id);
		chara.ChangeJob(EClass.pc.job.id);
		string text = "";
		foreach (Element value in chara.elements.dict.Values)
		{
			if (!(value.source.category != "attribute"))
			{
				Element orCreateElement = EClass.pc.elements.GetOrCreateElement(value.id);
				if (value.vBase > orCreateElement.vBase)
				{
					text = text + "Fixing Base Value:" + orCreateElement.Name + " Before:" + orCreateElement.vBase + " Now:" + (value.vBase + 1) + Environment.NewLine;
					EClass.pc.elements.ModBase(orCreateElement.id, value.vBase - orCreateElement.vBase + 1);
				}
			}
		}
		return text + "Fixed!";
	}

	[ConsoleCommand("")]
	public static string Fix_LostCore()
	{
		if (!EClass._zone.IsPCFaction)
		{
			return "Not in base.";
		}
		foreach (Thing thing in EClass._map.things)
		{
			if (thing.trait is TraitCoreZone)
			{
				return "Base already has core.";
			}
		}
		if (EClass.pc.things.Find((Thing t) => t.trait is TraitCoreZone) != null)
		{
			return "Player has core.";
		}
		EClass._zone.AddCard(ThingGen.Create("core_zone"), EClass._zone.bounds.GetCenterPos().GetNearestPoint());
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string Fix_RemoveDemitas()
	{
		List<Chara> list = new List<Chara>();
		foreach (Chara value in EClass.game.cards.globalCharas.Values)
		{
			if (value.id == "demitas" && value.currentZone == EClass._zone)
			{
				list.Add(value);
			}
		}
		if (list.Count > 1)
		{
			Chara chara = list[1];
			chara.RemoveGlobal();
			chara.homeBranch.BanishMember(chara);
			chara.Destroy();
			return "Demitas Removed!";
		}
		return "Not enough Demitas!";
	}

	[ConsoleCommand("")]
	public static string Fix_RemoveAshland()
	{
		List<Chara> list = new List<Chara>();
		foreach (Chara value in EClass.game.cards.globalCharas.Values)
		{
			if (value.id == "ashland")
			{
				list.Add(value);
			}
		}
		if (list.Count > 1)
		{
			Chara chara = list[1];
			chara.RemoveGlobal();
			chara.homeBranch.BanishMember(chara);
			chara.Destroy();
			return "Ashland Removed!";
		}
		return "Not enough Ashland!";
	}

	[ConsoleCommand("")]
	public static string Fix_RemoveDesignations()
	{
		EClass._map.ForeachCell(delegate(Cell c)
		{
			if (c.detail != null && c.detail.designation != null)
			{
				c.detail.designation.taskList.Remove(c.detail.designation);
			}
		});
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string ListChara()
	{
		string text = "";
		foreach (SourceChara.Row row in EClass.sources.charas.rows)
		{
			text = text + row.id + "\n";
		}
		return text;
	}

	[ConsoleCommand("")]
	public static string ListThing()
	{
		string text = "";
		foreach (SourceThing.Row row in EClass.sources.things.rows)
		{
			text = text + row.id + "\n";
		}
		return text;
	}

	[ConsoleCommand("")]
	public static string SetElement(string alias, int value, int potential = 100)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		SourceElement.Row row = EClass.sources.elements.alias.TryGetValue(alias);
		if (row == null)
		{
			return "Element not found.";
		}
		if (row.type == "Feat")
		{
			EClass.pc.SetFeat(row.id, value, msg: true);
		}
		else
		{
			EClass.pc.elements.SetBase(row.id, value, potential);
		}
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string SpawnBoss(string id)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (EClass.sources.charas.map.ContainsKey(id))
		{
			Chara chara = EClass._zone.SpawnMob(EClass.pc.pos.GetNearestPoint(), SpawnSetting.Boss(id));
			return "Spawned " + chara.Name;
		}
		return "'" + id + "' does not exist in the database.";
	}

	[ConsoleCommand("")]
	public static string Spawn(string id, int num = 1, string aliasMat = "", int objLv = -1)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (EClass.sources.things.map.ContainsKey(id))
		{
			Thing thing = ThingGen.Create(id, -1, objLv).SetNum(num);
			if (!aliasMat.IsEmpty())
			{
				thing.ChangeMaterial(aliasMat);
			}
			EClass._zone.AddCard(thing, EClass.pc.pos);
			return "Spawned " + thing.Name;
		}
		_ = EClass.sources.charas.map;
		if (EClass.sources.charas.map.ContainsKey(id))
		{
			Chara chara = CharaGen.Create(id);
			if (objLv != -1)
			{
				chara.SetLv(objLv);
			}
			EClass._zone.AddCard(chara, EClass.pc.pos);
			return "Spawned " + chara.Name;
		}
		return "'" + id + "' does not exist in the database.";
	}

	[ConsoleCommand("")]
	public static string SpawnFigure(string id)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (!EClass.sources.charas.map.ContainsKey(id))
		{
			return "'" + id + "' does not exist in the database.";
		}
		Thing thing = ThingGen.Create("figure");
		Thing thing2 = ThingGen.Create("figure3");
		string c_idRefCard = (thing2.c_idRefCard = id);
		thing.c_idRefCard = c_idRefCard;
		EClass.pc.DropThing(thing);
		EClass.pc.DropThing(thing2);
		return "Spawned figures for '" + id + "'";
	}

	[ConsoleCommand("")]
	public static string TestSpawn(int lv, int num, int lvRange = -1)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (EClass._zone is Zone_Arena)
		{
			EClass._zone._dangerLv = lv;
		}
		foreach (Chara item in EClass._map.charas.Where((Chara c) => c.HasEditorTag(EditorTag.SpawnTest)).ToList())
		{
			item.Destroy();
		}
		for (int num2 = 0; num2 < num; num2++)
		{
			EClass._zone.SpawnMob(EClass.pc.pos.GetNearestPoint(allowBlock: false, allowChara: false, allowInstalled: false, ignoreCenter: true), new SpawnSetting
			{
				filterLv = lv,
				levelRange = lvRange
			}).AddEditorTag(EditorTag.SpawnTest);
		}
		return "Spawned.";
	}

	[ConsoleCommand("")]
	public static string ResetPetUpgrades()
	{
		foreach (Chara value in EClass.game.cards.globalCharas.Values)
		{
			if (value.IsPCFaction)
			{
				value.ResetUpgrade();
			}
		}
		return "Not Implemented.";
	}

	[ConsoleCommand("")]
	public static string ResetPrincipalSeals()
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.game.principal.modified.Clear();
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string GodMode()
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.pc.Revive();
		EClass.pc.hp = EClass.pc.MaxHP;
		return "I'm God!";
	}

	[ConsoleCommand("")]
	public static string ModFame(int amount)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.player.ModFame(amount);
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string MaxFame()
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (EClass.player.CountKeyItem("license_adv") == 0)
		{
			EClass.player.ModKeyItem("license_adv");
		}
		EClass.player.ModFame(int.MaxValue);
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string ModKarma(int amount)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.player.ModKarma(amount);
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string ModContribution(int amount)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		Guild.GetCurrentGuild()?.AddContribution(amount);
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string Rust()
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.pc.things.Foreach(delegate(Thing t)
		{
			t.ModEncLv(-100);
		});
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string HelpMeImStuck()
	{
		if (EClass._zone.IsRegion)
		{
			return "Really?";
		}
		EClass.pc.Teleport(EClass._map.GetRandomSurface(centered: false, walkable: true, allowWater: true), silent: false, force: true);
		if (!EClass.pc.HasCondition<ConDim>())
		{
			EClass.pc.AddCondition<ConDim>(100, force: true);
		}
		if (!EClass.pc.HasCondition<ConConfuse>())
		{
			EClass.pc.AddCondition<ConConfuse>(100, force: true);
		}
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string FlyMode()
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.pc.AddCondition<ConLevitate>();
		return "I can fly!";
	}

	[ConsoleCommand("")]
	public static string AddBodyPart(BodyCode bodyCode)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		_AddBodyPart(bodyCode);
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string RemoveBodyPart(BodyCode bodyCode)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		_RemoveBodyPart(bodyCode);
		return "Done.";
	}

	public static void _AddBodyPart(BodyCode bodyCode)
	{
		EClass.pc.body.AddBodyPart((int)bodyCode);
		EClass.pc.body.RefreshBodyParts();
		WidgetEquip.OnChangeBodyPart();
	}

	public static void _RemoveBodyPart(BodyCode bodyCode)
	{
		EClass.pc.body.RemoveBodyPart((int)bodyCode);
		EClass.pc.body.RefreshBodyParts();
		WidgetEquip.OnChangeBodyPart();
	}

	[ConsoleCommand("")]
	public static string ChangeRace(string id = "?")
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (EClass.sources.races.map.ContainsKey(id))
		{
			Thing thing = null;
			foreach (BodySlot slot in EClass.pc.body.slots)
			{
				if (slot.thing != null)
				{
					if (slot.thing.blessedState <= BlessedState.Cursed)
					{
						slot.thing.blessedState = BlessedState.Normal;
					}
					if (slot.thing.trait is TraitToolBelt)
					{
						thing = slot.thing;
					}
					EClass.pc.body.Unequip(slot);
				}
			}
			EClass.pc.body.RemoveBodyPart(45);
			EClass.pc.body.RemoveBodyPart(44);
			EClass.pc.ChangeRace(id);
			if (EClass.ui.IsInventoryOpen)
			{
				EClass.ui.ToggleInventory();
			}
			EClass.pc.body.AddBodyPart(45);
			EClass.pc.body.AddBodyPart(44);
			EClass.pc.body.Equip(thing);
			EClass.pc.body.RefreshBodyParts();
			WidgetEquip.OnChangeBodyPart();
			return "Done.";
		}
		string text = "";
		foreach (SourceRace.Row row in EClass.sources.races.rows)
		{
			text = text + row.id + " " + row.GetName() + Environment.NewLine;
		}
		return text;
	}

	[ConsoleCommand("")]
	public static string ResetAllAchievement()
	{
		Steam.ResetAllAchievement();
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string ResetAchievement(ID_Achievement id)
	{
		Steam.ResetAchievement(id);
		return "Done.";
	}

	[ConsoleCommand("")]
	public static string ChangeJob(string id = "?")
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (EClass.sources.jobs.map.ContainsKey(id))
		{
			EClass.pc.ChangeJob(id);
			EClass.player.RefreshDomain();
			return "Done.";
		}
		string text = "";
		foreach (SourceJob.Row row in EClass.sources.jobs.rows)
		{
			text = text + row.id + " " + row.GetName() + Environment.NewLine;
		}
		return text;
	}

	[ConsoleCommand("")]
	public static string FirstAdventurer()
	{
		string text = "Steam is not running.";
		DateTime dateTime = new DateTime(2024, 11, 3, 6, 0, 0);
		DateTimeOffset dateTimeOffset = (Application.isEditor ? new DateTimeOffset(2024, 11, 6, 1, 9, 0, default(TimeSpan)) : ((!SteamAPI.IsSteamRunning()) ? new DateTimeOffset(9999, 1, 1, 1, 9, 0, default(TimeSpan)) : DateTimeOffset.FromUnixTimeSeconds(SteamApps.GetEarliestPurchaseUnixTime(EClass.core.steam.steamworks.settings.applicationId))));
		dateTimeOffset = dateTimeOffset.ToOffset(new TimeSpan(9, 0, 0));
		text = ((dateTimeOffset < dateTime) ? "Valid: " : "Invalid: ");
		text = text + "Arrived North Tyris on " + dateTimeOffset.Year + " " + dateTimeOffset.Month + "/" + dateTimeOffset.Day + " " + dateTimeOffset.Hour + ":" + dateTimeOffset.Minute;
		return text + "  Eligible by " + dateTime.Year + " " + dateTime.Month + "/" + dateTime.Day + " " + dateTime.Hour + ":" + dateTime.Minute;
	}

	[ConsoleCommand("")]
	public static string RegenerateNames()
	{
		EClass.core.mods.InitLang();
		NameGen.list = null;
		AliasGen.list = null;
		AliasGen.listMix.Clear();
		AliasGen.listBuiltin.Clear();
		WordGen.listMix.Clear();
		WordGen.listBuiltin.Clear();
		NameGen.Init();
		AliasGen.Init();
		foreach (Chara chara in EClass._map.charas)
		{
			if (!chara.IsPC)
			{
				if (chara.source.name == "*r")
				{
					chara.c_altName = NameGen.getRandomName();
				}
				if (!chara._alias.IsEmpty())
				{
					chara._alias = AliasGen.GetRandomAlias();
				}
			}
		}
		return "Done!";
	}

	[ConsoleCommand("")]
	public static string Stats()
	{
		return string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat(string.Concat("" + "Fish Stolen: " + EClass.player.flags.fishStolen + Environment.NewLine, "Little Saved: ", EClass.player.little_saved.ToString(), Environment.NewLine), "Little Lost: ", EClass.player.little_dead.ToString(), Environment.NewLine), "Little Depart: ", EClass.player.stats.sistersDepart.ToString(), Environment.NewLine), "Cat Depart: ", EClass.player.stats.catDepart.ToString(), Environment.NewLine), "Angry Cats: ", EClass.player.stats.angryCats.ToString(), Environment.NewLine), "Love Made: ", EClass.player.stats.kimo.ToString(), Environment.NewLine), "Nefia Beaten: ", EClass.player.stats.nefiaBeaten.ToString(), Environment.NewLine), "Sheared: ", EClass.player.stats.shear.ToString(), Environment.NewLine), "Brushed: ", EClass.player.stats.brush.ToString(), Environment.NewLine), "Egg Hatched: ", EClass.player.stats.eggHatched.ToString(), Environment.NewLine), "Plowed: ", EClass.player.stats.plow.ToString(), Environment.NewLine), "Cleaned: ", EClass.player.stats.clean.ToString(), Environment.NewLine), "Unpaid Bill: ", EClass.player.unpaidBill.ToString(), Environment.NewLine), "Statue Shipped: ", EClass.player.flags.statueShipped.ToString(), Environment.NewLine);
	}

	[ConsoleCommand("")]
	public static string AllRecipe(bool forget = false)
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		if (forget)
		{
			EClass.player.recipes.knownRecipes.Clear();
		}
		else
		{
			EClass.debug.AddAllRecipes();
		}
		return "Done!";
	}

	[ConsoleCommand("")]
	public static string LastWish(string name)
	{
		string text = "";
		foreach (SourceBacker.Row row in EClass.sources.backers.rows)
		{
			if (row.name.Contains(name) || row.id.ToString() == name)
			{
				text = text + row.id + " valid?:" + row.valid + " lang:" + row.lang + " type:" + row.type + " destroyed:" + EClass.player.doneBackers.Contains(row.id) + " loc:" + (row.loc.IsEmpty() ? "random" : row.loc) + Environment.NewLine;
			}
		}
		if (text == "")
		{
			return "Not Found";
		}
		return text + Resources.Load<TextAsset>("logo2").text;
	}

	[ConsoleCommand("")]
	public static string ClearLastWishFlag()
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.player.doneBackers.Clear();
		return Resources.Load<TextAsset>("logo2").text + Environment.NewLine + "Done!";
	}

	[ConsoleCommand("")]
	public static string Resource()
	{
		if (!CheatEnabled())
		{
			return EnableCheat;
		}
		EClass.debug.SpawnCheatContainer();
		return "Resources spawned.";
	}

	public void Log(object o)
	{
		Debug.Log(o);
	}

	public void NextBGM()
	{
		if ((bool)SoundManager.current)
		{
			SoundManager.current.NextBGM();
		}
	}

	public void ToggleRevealMap()
	{
		revealMap = !revealMap;
		if (revealMap)
		{
			EClass._map.RevealAll();
		}
		SE.ClickGeneral();
	}

	public void LoadBroadcast()
	{
		TextAsset textAsset = Resources.Load<TextAsset>("Data/Text/broadcast");
		blines = textAsset.text.Split('-');
	}

	public void BroadcastNext()
	{
		LoadBroadcast();
		if (Input.GetKey(KeyCode.LeftControl))
		{
			bidx--;
		}
		bidx = Mathf.Clamp(bidx, 0, blines.Length - 1);
		string text = blines[bidx];
		bidx += ((!Input.GetKey(KeyCode.LeftShift)) ? 1 : (-1));
		EClass.pc.SayRaw(text.TrimNewLines());
	}
}
