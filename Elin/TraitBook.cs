using System;
using System.Collections.Generic;
using System.Linq;

public class TraitBook : TraitScroll
{
	public bool IsParchment => this is TraitParchment;

	public string IdItem => owner.GetStr(53);

	public string IdCat
	{
		get
		{
			if (!IsParchment)
			{
				return "Book";
			}
			return "Scroll";
		}
	}

	public virtual BookList.Item Item => GetNetItem(BookList.GetItem(IdItem, IdCat));

	public override bool CanStackTo(Thing to)
	{
		if (to.GetStr(53) == IdItem)
		{
			return to.GetStr(56) == owner.GetStr(56);
		}
		return false;
	}

	public override void OnCreate(int lv)
	{
		if (GetParam(1) != null)
		{
			owner.SetStr(53, GetParam(1));
		}
		else if (IdItem.IsEmpty())
		{
			owner.SetStr(53, BookList.GetRandomItem(IdCat).id);
		}
		owner.idSkin = Item.skin;
	}

	public override void OnSetOwner()
	{
		owner.idSkin = Item.skin;
	}

	public override void OnImportMap()
	{
		if (GetParam(1) != null)
		{
			owner.SetStr(53, GetParam(1));
		}
		owner.SetStr(56);
		owner.idSkin = Item.skin;
	}

	public override void SetName(ref string s)
	{
		string title = Item.title;
		if (!title.IsEmpty())
		{
			s = (IsParchment ? "_parchment" : "_book").lang(s, title);
		}
	}

	public override void OnRead(Chara c)
	{
		if (owner.c_lockLv > 0)
		{
			owner.c_lockLv = 0;
			c.Say("unseal", c, owner);
			c.PlaySound("open_bottle");
			if (owner.things.Count == 0)
			{
				c.Say("empty");
			}
			else
			{
				EClass.pc.PickOrDrop(EClass.pc.pos, owner.things[0]);
			}
		}
		BookList.Item item = Item;
		EClass.ui.AddLayer<LayerHelp>(IsParchment ? "LayerParchment" : "LayerBook").book.Show((IsParchment ? "Scroll/" : "Book/") + item.id, null, item.title.IsEmpty(owner.NameSimple), item);
	}

	public void SetNetBook(Net.BookData b)
	{
		owner.SetStr(56, b.id + "\n" + b.name + "\n" + b.msg);
		EClass.player.netBooks.Add(b.id);
	}

	protected BookList.Item GetNetItem(BookList.Item item)
	{
		string str = owner.GetStr(56);
		if (str.IsEmpty() || !Net.UGC || !Net.IsFeatureEnabled("book"))
		{
			return item;
		}
		string[] array = str.Split(new char[1] { '\n' }, 3);
		if (array.Length != 3)
		{
			return item;
		}
		List<string> list = new List<string> { "", "" };
		string[] array2 = array[2].Split(new char[1] { '\n' }, 14);
		array2[^1] = string.Join(' ', array2[^1].Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
		list.Add("{center}");
		list.AddRange(array2.Select((string l) => (!l.IsEmpty()) ? Sanitize(l) : ""));
		list.Add("");
		list.Add(array[1].IsEmpty() ? "unknownAuthor".lang() : Sanitize(array[1]));
		return new BookList.Item
		{
			id = item.id,
			skin = item.skin,
			title = "",
			author = "",
			lines = list.ToArray()
		};
		static string Sanitize(string t)
		{
			return "\u200b" + t.Replace("#", "#\u200b").Replace("<", "<\u200b");
		}
	}
}
