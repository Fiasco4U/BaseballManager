using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionUIMgr : Popup<OptionUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI bgm;
        public TextMeshProUGUI fx;
        public TextMeshProUGUI bgmDown;
        public TextMeshProUGUI bgmUp;
        public TextMeshProUGUI fxDown;
        public TextMeshProUGUI fxUp;
        public TextMeshProUGUI close;
    }

    [Serializable]
    struct Btn
    {
        public Button bgmDown;
        public Button bgmUp;
        public Button fxDown;
        public Button fxUp;
        public Button close;
    }

    [Serializable]
    struct Img
    {
        public Image[] bgms;
        public Image[] fxs;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;
    [SerializeField] Img img;
    [SerializeField] Color[] stepColors;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.bgmDown, () => OnBgmClick(-1), "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.bgmUp, () => OnBgmClick(1), "SFX_UI_Click");
        UIMgr.instance.AddButtonAction(btn.fxDown, () => OnFxClick(-1), string.Empty);
        UIMgr.instance.AddButtonAction(btn.fxUp, () => OnFxClick(1), string.Empty);
        UIMgr.instance.AddButtonAction(btn.close, Hide, "SFX_UI_Close");

        tmp.title.text = CSVMgr.instance.GetString("OPTION_TITLE");
        tmp.bgm.text = CSVMgr.instance.GetString("OPTION_TXT_BGM");
        tmp.fx.text = CSVMgr.instance.GetString("OPTION_TXT_FX");
        tmp.bgmDown.text = CSVMgr.instance.GetString("OPTION_BTN_DOWN");
        tmp.bgmUp.text = CSVMgr.instance.GetString("OPTION_BTN_UP");
        tmp.fxDown.text = CSVMgr.instance.GetString("OPTION_BTN_DOWN");
        tmp.fxUp.text = CSVMgr.instance.GetString("OPTION_BTN_UP");
        tmp.close.text = CSVMgr.instance.GetString("COMMON_BTN_CONFIRM");

        UpdateScreen();
    }

    void UpdateScreen()
    {
        for (int i = 0; i < img.bgms.Length; i++)
        {
            img.bgms[i].color = stepColors[i < OptionData.GetBgmStep() ? 1 : 0];
        }

        for (int i = 0; i < img.fxs.Length; i++)
        {
            img.fxs[i].color = stepColors[i < OptionData.GetFxStep() ? 1 : 0];
        }

        btn.bgmDown.interactable = OptionData.GetBgmStep() > 0;
        btn.bgmUp.interactable = OptionData.GetBgmStep() < OptionData.GetStepCnt();
        btn.fxDown.interactable = OptionData.GetFxStep() > 0;
        btn.fxUp.interactable = OptionData.GetFxStep() < OptionData.GetStepCnt();
    }

    void OnBgmClick(int change)
    {
        OptionData.SetBgmStep(OptionData.GetBgmStep() + change);
        ResourceMgr.instance.UpdateVolume();

        UpdateScreen();
    }

    void OnFxClick(int change)
    {
        OptionData.SetFxStep(OptionData.GetFxStep() + change);
        ResourceMgr.instance.PlayFX("SFX_UI_Click");

        UpdateScreen();
    }
}
