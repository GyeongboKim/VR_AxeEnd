using UnityEngine;

public class UI_Scene : UI_Base
{
    [SerializeField] protected bool _isWorldSpace = true;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        Managers.UI.SetCanvas(gameObject, sort: false, isWorldSpace: _isWorldSpace);
        return true;
    }
}
