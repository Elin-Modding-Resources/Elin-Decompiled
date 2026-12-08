using Cysharp.Threading.Tasks;

public class TraitParchmentBottle : TraitParchment
{
	public override bool CanBeSmashedToDeath => true;

	public override bool CanBeAttacked => !EClass._zone.IsPCFactionOrTent;

	public override ThrowType ThrowType => ThrowType.Vase;

	public override BookList.Item Item => GetNetItem(BottleMessageList.GetItem(base.IdItem));

	public override string LangUse => "bottle_act";

	public override bool CanUse(Chara c, Point p)
	{
		if (owner.c_lockLv == 0 && p.cell.IsTopWaterAndNoSnow)
		{
			return Net.CanSendBook;
		}
		return false;
	}

	public override bool OnUse(Chara c, Point p)
	{
		string bookDisabledReason = Net.GetBookDisabledReason();
		if (bookDisabledReason != null)
		{
			Msg.SayRaw(bookDisabledReason);
		}
		else
		{
			LayerWriteLetter.Open(BookCategory.Bottle, delegate(string text)
			{
				SendBottleAdriftAsync(c, text).Forget();
			});
		}
		return false;
	}

	private async UniTaskVoid SendBottleAdriftAsync(Chara c, string text)
	{
		Game lastGame = EClass.game;
		string text2 = await Net.SendBookAsync(EClass.pc.NameTitled, text, BookCategory.Bottle, Lang.langCode);
		if (lastGame != EClass.game)
		{
			return;
		}
		if (text2 != null)
		{
			Msg.SayRaw(text2);
			return;
		}
		if (!owner.isDestroyed && owner.GetRootCard() == c)
		{
			owner.ModNum(-1);
		}
		c.PlaySound("fish_splash");
		Msg.Say("bottle_adrift");
	}

	public override void OnCreate(int lv)
	{
		owner.SetStr(53, BottleMessageList.GetRandomItem().id);
		owner.c_lockLv = 1;
		string id;
		int num;
		if (!EClass._zone.IsUserZone && EClass.rnd(4) != 0)
		{
			id = "money";
			num = EClass.rnd(EClass.rnd(EClass.rnd(EClass.rnd(500)))) + 1;
			Rand.SetSeed(owner.uid);
			if (EClass.rnd(5) == 0)
			{
				SetId("scratchcard", 1);
			}
			if (EClass.rnd(10) == 0)
			{
				SetId("234", 1);
			}
			if (EClass.rnd(20) == 0)
			{
				SetId("medal", 1);
			}
			if (EClass.rnd(30) == 0)
			{
				SetId("map_treasure", 1);
			}
			if (EClass.rnd(50) == 0)
			{
				SetId("ticket_fortune", 1);
			}
			if (EClass.rnd(100) == 0)
			{
				SetId("1084", 1);
			}
			if (EClass.rnd(500) == 9)
			{
				SetId("book_exp", 1);
			}
			Rand.SetSeed();
			owner.AddCard(ThingGen.Create(id, -1, EClass.pc.FameLv).SetNum(num));
		}
		void SetId(string _id, int _num)
		{
			id = _id;
			num = _num;
		}
	}

	public override void OnRead(Chara c)
	{
		if (owner.c_lockLv > 0 && !EClass._zone.IsUserZone)
		{
			Net.BookData randomBook = Net.GetRandomBook(BookCategory.Bottle);
			if (randomBook != null && EClass.rnd(2) == 0)
			{
				SetNetBook(randomBook);
			}
		}
		base.OnRead(c);
	}

	public override void SetName(ref string s)
	{
		base.SetName(ref s);
		if (owner.c_lockLv != 0)
		{
			s = s + Lang.space + "_sealed".lang();
		}
	}
}
