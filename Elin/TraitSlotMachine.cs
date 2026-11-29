public class TraitSlotMachine : TraitGamble
{
	public override string idMsg => "use_slot";

	public override bool CanUse(Chara c)
	{
		return owner.isOn;
	}

	public override bool OnUse(Chara c)
	{
		MiniGame.Activate(MiniGame.Type.Slot);
		return false;
	}

	public override void OnDie()
	{
		EClass._zone.AddCard(ThingGen.Create("casino_coin").SetNum(EClass.rnd(EClass.rnd(EClass.rnd(EClass.rnd(1000)))) + 1), owner.pos);
	}
}
