using NUnit.Framework;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class BoardPointerDuringCameraTests
    {
        [Test]
        public void ASpaceThatSlidesUnderTheMouseOpensNothing()
        {
            var owner = new GameObject("Router");
            var property = ScriptableObject.CreateInstance<PropertyDefinitionSO>();
            try
            {
                var router = owner.AddComponent<BoardSpaceInteractionRouter>();
                int opened = 0;
                router.PropertyEntered += _ => opened++;

                router.IsViewMoving = true;
                router.Enter(property);
                router.Move(property);
                Assert.That(opened, Is.Zero);

                router.IsViewMoving = false;
                Assert.That(opened, Is.Zero, "The mouse has not moved yet.");
                router.Move(property);
                router.Move(property);
                Assert.That(opened, Is.EqualTo(1), "Pointing at the space works again, once.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(property);
            }
        }
    }
}
