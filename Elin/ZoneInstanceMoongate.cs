public class ZoneInstanceMoongate : ZoneInstance
{
	public override void OnLeaveZone()
	{
		LayerMoongate.AskLike(EClass._zone.idUser);
	}
}
