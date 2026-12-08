using UnityEngine;

public class TCOrbitChara : TCOrbit
{
	public GameObject goIcon;

	public SpriteRenderer iconRelation;

	public SpriteRenderer iconStatus;

	public SpriteRenderer barHP;

	public SpriteRenderer bgHP;

	public SpriteRenderer barHP2;

	public SpriteRenderer bgHP2;

	public new Chara owner;

	private float timer;

	private bool showHP;

	private bool showIcon;

	private bool showHP2;

	public override void OnSetOwner()
	{
		owner = base.owner as Chara;
		RenderData data = owner.renderer.data;
		goIcon.transform.SetLocalPositionY(data.offset.y + data.size.y + 0.32f + owner.Pref.heightFix);
		timer = 0f;
		Refresh();
		RefreshAll();
	}

	public override void Refresh()
	{
		timer += Time.deltaTime;
		if (timer > 0.2f)
		{
			timer = 0f;
			RefreshAll();
		}
		if ((!owner.isHidden || EMono.pc.CanSee(owner)) && (showHP || showHP2 || showIcon))
		{
			if (!base.gameObject.activeSelf)
			{
				base.gameObject.SetActive(value: true);
			}
			base.transform.position = owner.renderer.position;
		}
		else if (base.gameObject.activeSelf)
		{
			base.gameObject.SetActive(value: false);
		}
	}

	public override void RefreshAll()
	{
		GameSetting.UISetting.OrbitColor.COLOR cOLOR = (owner.IsPCFaction ? EMono.setting.ui.orbitColor.ally : (owner.IsPCFactionMinion ? EMono.setting.ui.orbitColor.pet : (owner.IsHostile() ? EMono.setting.ui.orbitColor.enemy : EMono.setting.ui.orbitColor.neutral)));
		if ((bool)barHP2)
		{
			barHP2.color = EMono.setting.ui.orbitColor.pet.HP;
			bgHP2.color = EMono.setting.ui.orbitColor.pet.BGHP;
		}
		barHP.color = cOLOR.HP;
		bgHP.color = cOLOR.BGHP;
		showHP = (showHP2 = (showIcon = false));
		if (owner.isDead || owner.host != null)
		{
			return;
		}
		_ = owner.ai;
		_ = EMono.core.refs.orbitIcons;
		Emo2 emo = owner.emoIcon;
		if (emo == Emo2.none)
		{
			if (!owner.IsPC && !owner.IsHostile() && ((owner.affinity.CanGiveCard() && !EMono.player.codex.DroppedCard(owner.id)) || owner.GetInt(71) == -2))
			{
				emo = Emo2.hintEvent;
			}
			else if (owner.isRestocking && (!owner.IsPCParty || EMono._zone.IsPCFaction) && owner.trait.GetRestockedIcon() != Emo2.none && !(EMono._zone is Zone_Dungeon) && !EMono._zone.IsInstance)
			{
				emo = owner.trait.GetRestockedIcon();
			}
			else if ((owner.quest != null && EMono.game.quests.list.Contains(owner.quest)) || owner.trait.ShouldShowQuestIcon())
			{
				emo = Emo2.hint;
			}
		}
		if (EMono.player.currentHotItem.Thing != null && EMono.player.currentHotItem.Thing.trait.GetHeldEmo(owner) != Emo2.none)
		{
			emo = EMono.player.currentHotItem.Thing.trait.GetHeldEmo(owner);
		}
		showIcon = emo != Emo2.none;
		if (showIcon)
		{
			iconStatus.sprite = EMono.core.refs.spritesEmo[(int)emo];
		}
		iconStatus.SetActive(showIcon);
		bool num = owner.isChara && owner.HasElement(1421);
		float num2 = (float)owner.hp / (float)owner.MaxHP;
		showHP = num2 < 0.9f && (owner.IsPCParty || owner.IsPCPartyMinion || owner.IsHostile() || (owner.enemy != null && owner.enemy.IsPCParty));
		if (num && num2 <= 0f)
		{
			barHP.color = cOLOR.MP;
			bgHP.color = cOLOR.BGMP;
			num2 = (float)owner.mana.value / (float)owner.mana.max;
			showHP = true;
		}
		if (showHP)
		{
			barHP.transform.SetLocalScaleX(Mathf.Max(0.1f, num2));
			barHP.SetActive(enable: true);
			bgHP.SetActive(enable: true);
		}
		else
		{
			barHP.SetActive(enable: false);
			bgHP.SetActive(enable: false);
		}
		if ((bool)barHP2)
		{
			float num3 = Mathf.Min(1f, (owner.parasite != null) ? ((float)owner.parasite.hp / (float)owner.parasite.MaxHP) : 1f, (owner.ride != null) ? ((float)owner.ride.hp / (float)owner.ride.MaxHP) : 1f);
			showHP2 = num3 < 0.9f;
			if (showHP2)
			{
				barHP2.transform.SetLocalScaleX(Mathf.Max(0f, num3));
				barHP2.SetActive(enable: true);
				bgHP2.SetActive(enable: true);
			}
			else
			{
				barHP2.SetActive(enable: false);
				bgHP2.SetActive(enable: false);
			}
		}
	}
}
