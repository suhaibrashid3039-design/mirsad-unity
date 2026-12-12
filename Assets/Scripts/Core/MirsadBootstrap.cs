using UnityEngine;
using MirsadUnity.Core;
using MirsadUnity.Engine;
using MirsadUnity.World;
using MirsadUnity.UI;

namespace MirsadUnity.Core
{
    public class MirsadBootstrap : MonoBehaviour
    {
        private MirsadStorage _storage;
        private MirsadCommandStack _cmd;
        private Mirsad3DViewport _viewport3d;
        private MirsadAppUI _ui;

        private void Awake()
        {
            Application.targetFrameRate = 120;
            _storage = new MirsadStorage();
            _cmd = new MirsadCommandStack();

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("MainCamera");
                cam = camGo.AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.12f, 1f);

            var vpGo = new GameObject("Mirsad3DViewport");
            _viewport3d = vpGo.AddComponent<Mirsad3DViewport>();
            _viewport3d.Initialize(cam);

            var uiGo = new GameObject("MirsadAppUI");
            _ui = uiGo.AddComponent<MirsadAppUI>();
            _ui.Initialize(_storage, _cmd, () => _viewport3d.RebuildFromProject(_storage.CurrentProject));
        }

        private void Update()
        {
            _storage?.TickAutosave();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) _storage?.SaveCurrent("");
        }

        private void OnApplicationQuit()
        {
            _storage?.SaveCurrent("");
        }
    }
}