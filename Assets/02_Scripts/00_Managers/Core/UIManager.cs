using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class UIManager : Singleton<UIManager>
{
    int _order = 10;

    readonly Stack<UI_Popup> _popupStack = new Stack<UI_Popup>();
    readonly List<UI_WorldSpace> _worldSpaceUIs = new List<UI_WorldSpace>();
    UI_Scene _sceneUI = null;

    public UI_Scene SceneUI { get { return _sceneUI; } }

    GameObject _root;
    public GameObject Root
    {
        get
        {
            if (_root == null)
            {
                _root = GameObject.Find("@UI_Root");
                if (_root == null)
                    _root = new GameObject { name = "@UI_Root" };
            }

            return _root;
        }
    }

    public void SetCanvas(GameObject go, bool sort = true, bool isWorldSpace = true)
    {
        if (go == null)
            return;

        Canvas canvas = Utils.GetOrAddComponent<Canvas>(go);
        Utils.GetOrAddComponent<GraphicRaycaster>(go);

        if (isWorldSpace)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = GetUICamera();
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
        }

        if (sort)
        {
            canvas.sortingOrder = _order;
            _order++;
        }
        else
        {
            canvas.sortingOrder = 0;
        }
    }

    public T ShowSceneUI<T>(string name = null) where T : UI_Scene
    {
        string key = ResolvePrefabKey<T>(name);
        GameObject go = Managers.Resource.Instantiate(key, Root.transform);
        if (go == null)
            return null;

        T sceneUI = Utils.GetOrAddComponent<T>(go);
        _sceneUI = sceneUI;
        return sceneUI;
    }

    public T ShowPopupUI<T>(string name = null) where T : UI_Popup
    {
        string key = ResolvePrefabKey<T>(name);
        GameObject go = Managers.Resource.Instantiate(key, Root.transform);
        if (go == null)
            return null;

        T popup = Utils.GetOrAddComponent<T>(go);
        _popupStack.Push(popup);
        return popup;
    }

    public T ShowWorldSpaceUI<T>(Vector3 position, Quaternion rotation, Transform parent = null, string name = null) where T : UI_WorldSpace
    {
        string key = ResolvePrefabKey<T>(name);
        Transform targetParent = parent != null ? parent : Root.transform;
        GameObject go = Managers.Resource.Instantiate(key, position, rotation, targetParent);
        if (go == null)
            return null;

        T worldUI = Utils.GetOrAddComponent<T>(go);
        if (!_worldSpaceUIs.Contains(worldUI))
            _worldSpaceUIs.Add(worldUI);

        return worldUI;
    }

    public void CloseWorldSpaceUI(UI_WorldSpace ui)
    {
        if (ui == null)
            return;

        _worldSpaceUIs.Remove(ui);
        Managers.Resource.Destroy(ui.gameObject);
    }

    public void ClosePopupUI(UI_Popup popup)
    {
        if (_popupStack.Count == 0 || popup == null)
            return;

        if (_popupStack.Peek() != popup)
        {
            Debug.LogWarning($"[UIManager] ClosePopupUI ignored: {popup.name} is not top of popup stack.");
            return;
        }

        ClosePopupUI();
    }

    public void ClosePopupUI()
    {
        if (_popupStack.Count == 0)
            return;

        UI_Popup popup = _popupStack.Pop();
        if (popup != null)
            Managers.Resource.Destroy(popup.gameObject);

        _order = Mathf.Max(10, _order - 1);
    }

    public void CloseAllPopupUI()
    {
        while (_popupStack.Count > 0)
            ClosePopupUI();
    }

    public T MakeSubItem<T>(Transform parent = null, string name = null) where T : UI_Base
    {
        string key = ResolvePrefabKey<T>(name);
        GameObject go = Managers.Resource.Instantiate(key, parent);
        if (go == null)
            return null;

        return Utils.GetOrAddComponent<T>(go);
    }

    public void Clear()
    {
        CloseAllPopupUI();

        for (int i = _worldSpaceUIs.Count - 1; i >= 0; i--)
        {
            if (_worldSpaceUIs[i] != null)
                Managers.Resource.Destroy(_worldSpaceUIs[i].gameObject);
        }
        _worldSpaceUIs.Clear();

        if (_sceneUI != null)
        {
            Managers.Resource.Destroy(_sceneUI.gameObject);
            _sceneUI = null;
        }

        _order = 10;
    }

    string ResolvePrefabKey<T>(string name)
    {
        if (string.IsNullOrEmpty(name))
            name = typeof(T).Name;

        if (Managers.Resource != null && Managers.Resource.Load<GameObject>(name) != null)
            return name;

        return name.EndsWith(".prefab") ? name : $"{name}.prefab";
    }

    Camera GetUICamera()
    {
        if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
        {
            Camera headCam = Managers.Object.PlayerRig.HeadTransform.GetComponent<Camera>();
            if (headCam != null)
                return headCam;
        }

        return Camera.main;
    }
}
