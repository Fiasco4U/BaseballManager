using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NewsUIMgr : Popup<NewsUIMgr>
{
    [Serializable]
    struct TMP
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI news;
        public TextMeshProUGUI close;
    }

    [Serializable]
    struct Btn
    {
        public Button close;
    }

    [SerializeField] TMP tmp;
    [SerializeField] Btn btn;

    public override void SetScreen()
    {
        UIMgr.instance.AddButtonAction(btn.close, Hide, "SFX_UI_Close");

        tmp.title.text = CSVMgr.instance.GetString("NEWS_TITLE");
        tmp.close.text = CSVMgr.instance.GetString("COMMON_BTN_CONFIRM");
        tmp.news.text = LeagueMgr.instance.GetNewsText();
    }
}
