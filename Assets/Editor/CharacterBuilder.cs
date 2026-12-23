using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Solverde.EditorTools
{
    /// <summary>Cria AnimatorController (blend trees de 8 direcoes) e prefab de cada personagem.</summary>
    public static class CharacterBuilder
    {
        public static void Slice(CharacterMeta c)
        {
            var pivot = new Vector2((float)c.ax / c.fw, 1f - (float)c.ay / c.fh);
            foreach (AnimMeta a in c.anims) ArtImporter.Slice(a.file, c.fw, c.fh, pivot);
        }

        public static GameObject Build(CharacterMeta c, Material lit, Material shadow)
        {
            Directory.CreateDirectory("Assets/Animations");
            Directory.CreateDirectory("Assets/Prefabs/Characters");
            AnimatorController controller = Controller(c);
            var go = new GameObject(c.id);
            try
            {
                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = ArtImporter.Load(c.anims[0].file)[0];
                sprite.sharedMaterial = lit;
                sprite.sortingLayerName = Layers.World;
                go.AddComponent<Animator>().runtimeAnimatorController = controller;
                go.AddComponent<CharacterAnimator>();
                go.AddComponent<PathMover>();
                var body = go.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                go.AddComponent<CircleCollider2D>().radius = 0.13f; // pes
                go.AddComponent<YSort>().Dynamic = true;
                if (c.id.StartsWith("mob_")) { go.AddComponent<Combatant>(); go.AddComponent<MonsterController>(); }

                var ground = new GameObject("Sombra");
                ground.transform.SetParent(go.transform, false);
                var s = ground.AddComponent<SpriteRenderer>();
                s.sprite = ArtImporter.Load("Effects/char_shadow.png")[0];
                s.sharedMaterial = shadow;
                s.sortingLayerName = Layers.Shadows;
                return PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/Characters/" + c.id + ".prefab");
            }
            finally { Object.DestroyImmediate(go); }
        }

        private static AnimatorController Controller(CharacterMeta c)
        {
            string path = "Assets/Animations/" + c.id + ".controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("DirX", AnimatorControllerParameterType.Float);
            controller.AddParameter("DirY", AnimatorControllerParameterType.Float);
            controller.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = State(controller, c, "idle"), walk = State(controller, c, "walk");
            machine.defaultState = idle;
            Instant(idle.AddTransition(walk)).AddCondition(AnimatorConditionMode.If, 0f, "Moving");
            Instant(walk.AddTransition(idle)).AddCondition(AnimatorConditionMode.IfNot, 0f, "Moving");

            foreach (AnimMeta a in c.anims.Where(a => !a.loop))
            {
                AnimatorState state = State(controller, c, a.name);
                if (a.name == "sit") continue; // tocado e encerrado pelo CharacterAnimator
                controller.AddParameter(state.name, AnimatorControllerParameterType.Trigger);
                AnimatorStateTransition enter = Instant(machine.AddAnyStateTransition(state));
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, state.name);
                AnimatorStateTransition exit = Instant(state.AddTransition(idle));
                exit.hasExitTime = true;
                exit.exitTime = a.name == "death" ? 3f : 1f; // a queda permanece visivel antes de voltar
                if (a.name == "death") exit.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead"); // em combate, continua caido
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorStateTransition Instant(AnimatorStateTransition t) { t.hasExitTime = false; t.hasFixedDuration = true; t.duration = 0f; return t; }

        private static AnimatorState State(AnimatorController controller, CharacterMeta c, string animation)
        {
            AnimMeta a = c.anims.First(q => q.name == animation);
            Sprite[] sprites = ArtImporter.Load(a.file);
            AnimatorState state = controller.CreateBlendTreeInController(char.ToUpperInvariant(a.name[0]) + a.name.Substring(1), out BlendTree tree);
            tree.blendType = BlendTreeType.SimpleDirectional2D;
            tree.blendParameter = "DirX";
            tree.blendParameterY = "DirY";
            for (int d = 0; d < 8; d++)
            {
                var clip = new AnimationClip { name = a.name + "_" + d, frameRate = a.fps };
                var keys = new ObjectReferenceKeyframe[a.frames + 1];
                for (int i = 0; i <= a.frames; i++) keys[i] = new ObjectReferenceKeyframe { time = i / a.fps, value = sprites[d * a.frames + Mathf.Min(i, a.frames - 1)] };
                AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = a.loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.AddObjectToAsset(clip, controller);
                tree.AddChild(clip, CharacterAnimator.Directions[d]);
            }
            return state;
        }
    }
}
