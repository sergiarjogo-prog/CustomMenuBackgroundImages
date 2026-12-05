using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Modding;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CustomMenuBackgroundMod
{
    public class Settings
    {
        public string Selected = "Aleatorio";
    }

    public class CustomMenuBackground : Mod, IMenuMod, IGlobalSettings<Settings>
    {
        // 1000 = la imagen se dibuja encima de todo lo del fondo original.
        private const int SortingOrder = 1000;

        private Settings settings = new Settings();
        private string[] files = new string[0];
        private GameObject currentBg;

        public CustomMenuBackground() : base("Custom Menu Background") { }

        public override string GetVersion() => "0.2.0";

        // ---- Ajustes guardados ----
        public void OnLoadGlobal(Settings s) { settings = s ?? new Settings(); }
        public Settings OnSaveGlobal() { return settings; }

        // ---- Menu en Opciones > Mods ----
        public bool ToggleButtonInsideMenu => false;

        public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry? toggleButtonEntry)
        {
            RefreshFiles();

            var names = new List<string> { "Aleatorio" };
            names.AddRange(files.Select(f => Path.GetFileNameWithoutExtension(f)));

            return new List<IMenuMod.MenuEntry>
            {
                new IMenuMod.MenuEntry(
                    "Fondo",
                    names.ToArray(),
                    "Elige el fondo del menu principal",
                    i =>
                    {
                        settings.Selected = i == 0 ? "Aleatorio" : Path.GetFileName(files[i - 1]);
                        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Menu_Title")
                        {
                            ApplyBackground();
                        }
                    },
                    () =>
                    {
                        if (settings.Selected == "Aleatorio") return 0;
                        int idx = Array.FindIndex(files, f => Path.GetFileName(f) == settings.Selected);
                        return idx < 0 ? 0 : idx + 1;
                    })
            };
        }

        // ---- Inicio ----
        public override void Initialize()
        {
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnSceneChanged;

            Scene current = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (current.name == "Menu_Title")
            {
                ApplyBackground();
            }
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            if (to.name != "Menu_Title") return;
            ApplyBackground();
        }

        private void RefreshFiles()
        {
            string dir = Path.Combine(
                Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "images");

            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            files = Directory.GetFiles(dir)
                .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f)
                .ToArray();
        }

        private void ApplyBackground()
        {
            try
            {
                RefreshFiles();
                if (files.Length == 0)
                {
                    Log("No hay imagenes en la carpeta images.");
                    return;
                }

                string chosen = null;
                if (settings.Selected != "Aleatorio")
                {
                    chosen = files.FirstOrDefault(f => Path.GetFileName(f) == settings.Selected);
                }
                if (chosen == null)
                {
                    chosen = files[UnityEngine.Random.Range(0, files.Length)];
                }

                CreateBackground(chosen);
            }
            catch (Exception e)
            {
                LogError(e.ToString());
            }
        }

        private void CreateBackground(string path)
        {
            if (currentBg != null)
            {
                UnityEngine.Object.Destroy(currentBg);
                currentBg = null;
            }

            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));

            var sprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);

            Camera cam = Camera.main;
            if (cam == null && Camera.allCamerasCount > 0)
            {
                cam = Camera.allCameras[0];
            }
            if (cam == null)
            {
                Log("No se encontro ninguna camara en Menu_Title.");
                return;
            }

            var go = new GameObject("CustomMenuBackground");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = SortingOrder;

            float distance = 20f;
            go.transform.position = cam.transform.position + cam.transform.forward * distance;

            float viewH;
            if (cam.orthographic)
            {
                viewH = cam.orthographicSize * 2f;
            }
            else
            {
                viewH = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            }
            float viewW = viewH * cam.aspect;

            Vector2 size = sprite.bounds.size;
            float scale = Mathf.Max(viewW / size.x, viewH / size.y);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            currentBg = go;
            Log("Fondo cargado: " + Path.GetFileName(path));
        }
    }
}