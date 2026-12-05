using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public sealed class ProfileSlotUI
{
    public Button button;
    public Button clearButton;
    public Image frame;
    public Image selectedGlow;
    public Image skullIcon;
    public Image crystalIcon;
    public Image clockIcon;

    public TMP_Text profileLabel;
    public TMP_Text completionText;
    public TMP_Text progressText;
    public TMP_Text crystalText;
    public TMP_Text playTimeText;
    public TMP_Text locationText;

    public GameObject dataContent;
}
