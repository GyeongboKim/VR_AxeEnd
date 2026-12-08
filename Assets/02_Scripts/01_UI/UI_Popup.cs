using UnityEngine;

public class UI_Popup : UI_Base
{
    [SerializeField] protected bool _isWorldSpace = true;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        Managers.UI.SetCanvas(gameObject, sort: true, isWorldSpace: _isWorldSpace);
        return true;
    }

    public virtual void ClosePopupUI()
    {
        Managers.UI.ClosePopupUI(this);
    }
}
