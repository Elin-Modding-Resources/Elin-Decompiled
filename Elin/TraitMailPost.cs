using Cysharp.Threading.Tasks;

public class TraitMailPost : TraitSalaryChest
{
	public override void TrySetAct(ActPlan p)
	{
		base.TrySetAct(p);
		if (!p.altAction || !owner.IsInstalled || !EClass._zone.IsPCFaction || !Net.CanSendBook)
		{
			return;
		}
		p.TrySetAct("letter_act", delegate
		{
			string bookDisabledReason = Net.GetBookDisabledReason();
			if (bookDisabledReason != null)
			{
				Msg.SayRaw(bookDisabledReason);
			}
			else
			{
				LayerWriteLetter.Open(BookCategory.Letter, delegate(string text)
				{
					SendLetterAsync(text).Forget();
				});
			}
			return false;
		}, owner);
	}

	private static async UniTaskVoid SendLetterAsync(string text)
	{
		Game lastGame = EClass.game;
		string text2 = await Net.SendBookAsync(EClass.pc.NameTitled, text, BookCategory.Letter, Lang.langCode);
		if (lastGame == EClass.game)
		{
			if (text2 != null)
			{
				Msg.SayRaw(text2);
				return;
			}
			SE.Play("paper_drop");
			Msg.Say("letter_sent");
		}
	}
}
