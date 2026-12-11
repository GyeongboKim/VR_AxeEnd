using UnityEngine;

public class UI_Scene : UI_Base
{
    [SerializeField] protected bool _isWorldSpace = true;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        if (GetComponent<Canvas>() == null)
        {
            Canvas[] childCanvases = GetComponentsInChildren<Canvas>(true);
            if (childCanvases != null && childCanvases.Length > 0)
            {
                for (int i = 0; i < childCanvases.Length; i++)
                    Managers.UI.SetCanvas(childCanvases[i].gameObject, sort: false, isWorldSpace: _isWorldSpace);
                return true;
            }
        }

        Managers.UI.SetCanvas(gameObject, sort: false, isWorldSpace: _isWorldSpace);
        return true;
    }
}
