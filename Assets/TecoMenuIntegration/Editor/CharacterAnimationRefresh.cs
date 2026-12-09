using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TecoLoveStory.Editor
{
    public static class CharacterAnimationRefresh
    {
        private const string Path = "Assets/Animaciones/Personajes/Personaje Actual.controller";

        [MenuItem("Teco Love Story/Ajustar animaciones de personaje")]
        public static void Apply()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
            var focus = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animaciones/Personajes/FueraDeFoco.anim");
            if (controller == null || focus == null) throw new InvalidOperationException("Faltan el controlador o FueraDeFoco");
            var machine = controller.layers[0].stateMachine;
            var states = machine.states.Select(child => child.state).ToArray();
            var normal = states.FirstOrDefault(state => state.name == "Normal");
            var focusState = states.FirstOrDefault(state => state.name == "FueraDeFoco");
            if (normal == null || focusState == null || focusState.motion != focus)
                throw new InvalidOperationException("Estados Normal/FueraDeFoco incorrectos");

            // Dani's Pruebas node calls seSacude without first calling entraDerecha.
            // Start in Normal and let every existing Yarn trigger reach its state directly.
            machine.defaultState = normal;
            foreach (var pair in new[]
            {
                (trigger: "seCae", state: "Secae"),
                (trigger: "entraDerecha", state: "EntradaDerecha"),
                (trigger: "seSacude", state: "SeSacude"),
                (trigger: "seDesaparece", state: "Desaparece"),
                (trigger: "normal", state: "Normal")
            })
            {
                if (!controller.parameters.Any(parameter => parameter.name == pair.trigger &&
                    parameter.type == AnimatorControllerParameterType.Trigger))
                    throw new InvalidOperationException("Falta el Trigger original: " + pair.trigger);
                var target = states.FirstOrDefault(state => state.name == pair.state);
                if (target == null) throw new InvalidOperationException("Falta estado: " + pair.state);
                if (machine.anyStateTransitions.Any(transition => transition.destinationState == target &&
                    transition.conditions.Any(condition => condition.parameter == pair.trigger))) continue;
                var added = machine.AddAnyStateTransition(target);
                added.AddCondition(AnimatorConditionMode.If, 0f, pair.trigger);
                added.hasExitTime = false;
                added.duration = .05f;
                added.canTransitionToSelf = false;
            }
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("TECO_CHARACTER_ANIMATIONS_OK default=Normal focus=FueraDeFoco existingTriggers=5");
        }
    }
}
