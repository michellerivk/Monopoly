using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameAudio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    public sealed class UiSoundTests : PlayModeFlowFixture
    {
        private readonly List<Object> created = new();
        private readonly TestSounds testSounds = new();
        private AudioSource[] sources;
        private Button button;

        [UnitySetUp]
        public IEnumerator CreateAButton()
        {
            AudioPlayer player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<AudioPlayer>("Assets/GameAudio/Audio.prefab"));
            created.Add(player.gameObject);
            sources = References<AudioSource>(player, "sources");

            var window = new GameObject("Window", typeof(RectTransform), typeof(Canvas));
            created.Add(window);
            UiSounds sounds = window.AddComponent<UiSounds>();
            Change(sounds, "player", value => value.objectReferenceValue = player);
            Change(sounds, "hover", value => value.objectReferenceValue = testSounds.Create("Hover"));
            Change(sounds, "click", value => value.objectReferenceValue = testSounds.Create("Click"));
            Change(sounds, "disabled", value => value.objectReferenceValue = testSounds.Create("Disabled"));

            var owner = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(UiSoundTrigger), typeof(Button));
            owner.transform.SetParent(window.transform, false);
            button = owner.GetComponent<Button>();
            yield return null;
        }

        [TearDown]
        public void RemoveEverything()
        {
            foreach (Object item in created.Where(item => item != null)) Object.DestroyImmediate(item);
            created.Clear();
            testSounds.Dispose();
        }

        [UnityTest]
        public IEnumerator AButtonIsHeardUnderThePointerAndWhenItIsClicked()
        {
            PointAt();
            Assert.That(Heard(), Is.EqualTo(new[] { "Hover" }));

            Click();
            Assert.That(Heard(), Is.EqualTo(new[] { "Click", "Hover" }));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ADisabledButtonHasItsOwnSound()
        {
            button.interactable = false;

            PointAt();
            Assert.That(Heard(), Is.Empty);

            Click();
            Assert.That(Heard(), Is.EqualTo(new[] { "Disabled" }));
            yield return null;
        }

        [UnityTest]
        public IEnumerator AClickThatDisablesOrHidesTheButtonIsStillAClick()
        {
            button.onClick.AddListener(() =>
            {
                button.interactable = false;
                button.gameObject.SetActive(false);
            });

            Click();
            Assert.That(button.gameObject.activeSelf, Is.False);
            Assert.That(Heard(), Is.EqualTo(new[] { "Click" }));
            yield return null;
        }

        [UnityTest]
        public IEnumerator AnInvisibleButtonIsSilentUnderThePointer()
        {
            button.transition = Selectable.Transition.None;

            PointAt();
            Assert.That(Heard(), Is.Empty);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheKeyboardIsHeardAndTheRightMouseButtonIsNot()
        {
            Click(PointerEventData.InputButton.Right);
            Assert.That(Heard(), Is.Empty);

            ExecuteEvents.Execute(button.gameObject, new BaseEventData(null), ExecuteEvents.submitHandler);
            Assert.That(Heard(), Is.EqualTo(new[] { "Click" }));
            yield return null;
        }

        private void PointAt() =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(null), ExecuteEvents.pointerEnterHandler);

        private void Click(PointerEventData.InputButton with = PointerEventData.InputButton.Left)
        {
            var pointer = new PointerEventData(null) { button = with };
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        private string[] Heard() => testSounds.Heard(sources);
    }
}
