using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class LayerWriteLetter : ELayer
{
	public const int MaxLines = 14;

	public InputField input;

	public UIText textHint;

	public UIText textCount;

	public UIButton buttonSend;

	public UIButton buttonCancel;

	private Action<string> onSend;

	private bool composing;

	public static void Open(BookCategory cat, Action<string> onSend)
	{
		LayerWriteLetter layerWriteLetter = ELayer.ui.AddLayer<LayerWriteLetter>();
		bool flag = cat == BookCategory.Letter;
		layerWriteLetter.onSend = onSend;
		layerWriteLetter.textHint.SetText((flag ? "letter_write" : "bottle_write").lang());
		layerWriteLetter.buttonSend.mainText.SetText((flag ? "letter_send" : "bottle_act").lang());
		layerWriteLetter.input.characterLimit = ENetAdapter.Instance.BookChars;
		layerWriteLetter.RefreshCount();
	}

	public override void OnAfterInit()
	{
		input.onValueChanged.AddListener(delegate
		{
			RefreshCount();
		});
		input.onValidateInput = (string s, int i, char c) => (c != '\r' && (c != '\n' || s.Count((char x) => x == '\n') < 13)) ? ((c != '\t') ? c : ' ') : '\0';
		buttonSend.SetOnClick(Send);
		buttonCancel.SetOnClick(Close);
		input.Select();
		EInput.WaitReleaseKey();
	}

	private void RefreshCount()
	{
		textCount.SetText(input.text.Length + " / " + input.characterLimit);
	}

	private void Send()
	{
		if (input.text.Trim().IsEmpty())
		{
			SE.BeepSmall();
			input.Select();
		}
		else
		{
			string text = input.text;
			Close();
			onSend(text);
		}
	}

	private void Update()
	{
		bool num = composing;
		composing = !Input.compositionString.IsEmpty();
		if (!num && !composing && Input.GetKeyDown(KeyCode.Escape))
		{
			Close();
		}
	}

	public override void OnRightClick()
	{
	}

	public override void OnKill()
	{
		EInput.WaitReleaseKey();
	}
}
