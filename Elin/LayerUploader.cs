using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using IniParser.Model;
using UnityEngine;
using UnityEngine.UI;

public class LayerUploader : ELayer
{
	public static int nextUpload;

	public static char[] InvalidChars = new char[21]
	{
		'*', '&', '|', '#', '\\', '/', '?', '!', '"', '>',
		'<', ':', ';', '.', ',', '~', '@', '^', '$', '%',
		' '
	};

	public InputField inputId;

	public InputField inputWelcome;

	public IniData ini;

	public UIText textInvalidId;

	public UIText textNextUpload;

	public UIButton buttonUpload;

	public UIButton buttonSave;

	public UIButton toggleClearLocalCharas;

	public UIButton toggleAdult;

	public int limitSec;

	public HashSet<string> invalidIds = new HashSet<string>();

	[NonSerialized]
	public bool validId;

	private string savePath => CorePath.ZoneSaveUser + inputId.text + ".z";

	public override void OnInit()
	{
		ini = Core.GetElinIni();
		Net.RefreshNetFeatures().Forget();
		inputId.text = ELayer._map.custom?.id ?? "new_zone";
		Map map = ELayer._map;
		if (map.exportSetting == null)
		{
			map.exportSetting = new MapExportSetting();
		}
		MapExportSetting ex = ELayer._map.exportSetting;
		inputWelcome.text = ex.textWelcome.IsEmpty("");
		inputWelcome.onValueChanged.AddListener(delegate(string s)
		{
			ex.textWelcome = s;
		});
		toggleClearLocalCharas.SetToggle(ex.clearLocalCharas, delegate(bool on)
		{
			ex.clearLocalCharas = on;
		});
		toggleAdult.SetToggle(ELayer._map.exportSetting.tag.HasTag("adult"), delegate(bool on)
		{
			ELayer._map.exportSetting.tag = ELayer._map.exportSetting.tag.SetTag("adult", on);
			Debug.Log(ELayer._map.exportSetting.tag + " / " + ELayer._map.exportSetting.tag.HasTag("adult"));
		});
	}

	private void Update()
	{
		string text = inputId.text;
		validId = text.Length >= 3 && text.Length <= 64 && text.IndexOfAny(InvalidChars) == -1 && !text.Any(char.IsWhiteSpace) && !invalidIds.Contains(text);
		textInvalidId.SetActive(!validId);
		bool interactableWithAlpha = validId;
		buttonSave.SetInteractableWithAlpha(interactableWithAlpha);
		int num = nextUpload - (int)Time.realtimeSinceStartup;
		bool flag = ELayer.config.net.enable && !Net.IsFeatureEnabled("upload");
		textNextUpload.SetActive(flag || num > 0);
		if (flag || num > 0)
		{
			textNextUpload.text = (flag ? Net.GetNetFeatureDisabledReason("upload") : "net_nextUpload".lang(num.ToString() ?? ""));
			if (!ELayer.debug.enable)
			{
				interactableWithAlpha = false;
			}
		}
		buttonUpload.SetInteractableWithAlpha(interactableWithAlpha);
	}

	public override void OnKill()
	{
		if (validId)
		{
			SaveID();
		}
	}

	public void SaveID()
	{
		if (ELayer._map.custom != null)
		{
			ELayer._map.custom.id = inputId.text;
		}
	}

	public void ExportMap()
	{
		ELayer._zone.Export(savePath, null, usermap: true);
		Msg.Say("net_mapSaved".lang(savePath));
		SE.WriteJournal();
	}

	public void Upload()
	{
		if (!ELayer.config.net.enable)
		{
			ELayer.ui.Say("net_disabled");
		}
		else if (!Net.IsFeatureEnabled("upload"))
		{
			ELayer.ui.Say(Net.GetNetFeatureDisabledReason("upload"));
		}
		else if (ini.Global["agreed_usercontents_upload_terms"] != "yes")
		{
			string[] items = new string[3] { "readTerms", "agree", "disagree" };
			Dialog.List("dialogTermsOfUse".lang(), items, (string j) => j, delegate(int c, string d)
			{
				switch (c)
				{
				case 0:
					LayerHelp.Toggle("custom", "terms");
					return false;
				case 1:
					ini.Global["agreed_usercontents_upload_terms"] = "yes";
					Core.SaveElinIni(ini);
					Upload();
					break;
				}
				return true;
			}, canCancel: true);
		}
		else
		{
			Debug.Log("Uploading map");
			string text = inputId.text;
			SaveID();
			ExportMap();
			FileInfo fileInfo = new FileInfo(savePath);
			if (fileInfo.Exists && fileInfo.Length > ENetAdapter.Instance.MapBytes)
			{
				ELayer.ui.Say("sys_uploadTooLarge");
				return;
			}
			nextUpload = (int)Time.realtimeSinceStartup + limitSec;
			Net.UploadFileAsync(text, ELayer.pc.NameBraced, ELayer._zone.Name, savePath, Lang.langCode, (ELayer._zone is Zone_Tent) ? "Tent" : "Home", ELayer._map.exportSetting.tag).Forget();
		}
	}
}
