using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Solverde.EditorTools
{
    /// <summary>Sorting Layers, URP 2D e materiais.</summary>
    public static class ProjectSetup
    {
        /// <summary>Nome do jogo. Solverde e so a cidade. Ao mudar, acrescente o anterior em Progress.cs (FormerHomes).</summary>
        public const string GameName = "Ardelume";
        private const string Folder = "Assets/Settings";

        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            SortingLayers();
            Pipeline();
            PlayerSettings.productName = GameName;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.companyName = GameName;
            PlayerSettings.colorSpace = ColorSpace.Gamma; // mistura de sombras e luz igual a arte aprovada
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.antiAliasing = 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.vSyncCount = 1;
                QualitySettings.renderPipeline = GraphicsSettings.defaultRenderPipeline;
            }
        }

        private static void SortingLayers()
        {
            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty list = manager.FindProperty("m_SortingLayers");
            for (int i = 0; i < Layers.All.Length; i++)
            {
                bool exists = false;
                for (int j = 0; j < list.arraySize; j++) exists |= list.GetArrayElementAtIndex(j).FindPropertyRelative("name").stringValue == Layers.All[i];
                if (exists) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                SerializedProperty item = list.GetArrayElementAtIndex(list.arraySize - 1);
                item.FindPropertyRelative("name").stringValue = Layers.All[i];
                item.FindPropertyRelative("uniqueID").intValue = 71000 + i;
                item.FindPropertyRelative("locked").boolValue = false;
            }
            manager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void Pipeline()
        {
            string path = Folder + "/URP2D.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                var renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, Folder + "/Renderer2D.asset");
                asset = UniversalRenderPipelineAsset.Create(renderer);
                asset.supportsHDR = false; // preserva a paleta exata do pixel art
                asset.msaaSampleCount = 1;
                AssetDatabase.CreateAsset(asset, path);
            }
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;
        }

        public static Material Material(string name, string shaderName)
        {
            string path = "Assets/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("Shader nao encontrado: " + shaderName);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Faz a luz alcancar todas as Sorting Layers.</summary>
        public static Light2D Light(GameObject go, Light2D.LightType type, Color color, float intensity)
        {
            var light = go.AddComponent<Light2D>();
            light.lightType = type;
            light.color = color;
            light.intensity = intensity;
            var so = new SerializedObject(light);
            SerializedProperty ids = so.FindProperty("m_ApplyToSortingLayers");
            if (ids != null)
            {
                SortingLayer[] layers = SortingLayer.layers;
                ids.arraySize = layers.Length;
                for (int i = 0; i < layers.Length; i++) ids.GetArrayElementAtIndex(i).intValue = layers[i].id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return light;
        }
    }
}
