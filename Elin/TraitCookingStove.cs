public class TraitCookingStove : TraitStove
{
	public override bool Contains(RecipeSource r)
	{
		if (!base.Contains(r) && !(r.idFactory == "camppot") && !(r.idFactory == "mixer") && !(r.idFactory == "bbq") && !(r.idFactory == "bonfire") && !(r.idFactory == "chopper") && !(r.idFactory == "oven") && !(r.idFactory == "stove"))
		{
			return r.idFactory == "cauldron";
		}
		return true;
	}
}
