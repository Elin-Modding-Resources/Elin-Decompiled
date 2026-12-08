public class TraitMoongateEx : TraitMoongate
{
	public override bool OnUse(Chara c)
	{
		if (EClass.core.version.demo)
		{
			Msg.SayNothingHappen();
			return false;
		}
		Core.TryWarnMod(delegate
		{
			_OnUse();
		}, warn: false);
		return false;
	}

	public void _OnUse()
	{
		LayerMoongate.Open(this);
	}
}
