using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>Reflection and managed-math checks for the W6 wrapper surface.</summary>
    public class PhysicsWrapperTests
    {
        [Fact]
        public void PhysicalAndMatrixMethodsArePublic()
        {
            string[] physical =
            {
                "ApplyMoveForce", "ApplyTurnForce", "ApplyMoveSpeed", "ApplyTurnSpeed",
                "ApplyAirResistance", "ApplyFriction", "CheckCollision", "GetHasCollidedWith",
                "AddCollisionRecord", "AddToMovingList", "RemoveFromMovingList", "RemoveAndAdd",
                "ProcessEntityCollision", "GetCollisionRecord", "TryGetCollisionRecord"
            };
            foreach (string name in physical)
                Assert.True(typeof(CPhysical).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CPhysical." + name + " is missing");

            string[] matrix =
            {
                "GetPosition", "GetRight", "GetForward", "GetUp", "Translate", "Rotate",
                "RotateX", "RotateY", "RotateZ", "SetRotate", "SetRotateX", "SetRotateY",
                "SetRotateZ", "SetRotateXOnly", "SetRotateYOnly", "SetRotateZOnly",
                "SetTranslateOnly", "SetTranslate", "SetScale", "ResetOrientation",
                "SetUnity", "Reorthogonalise", "CopyOnlyMatrix", "CopyToRwMatrix", "Update",
                "Detach", "Attach", "AttachRW", "TransformPoint", "Multiply3x3"
            };
            foreach (string name in matrix)
                Assert.True(typeof(CMatrix).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CMatrix." + name + " is missing");

            foreach (string name in new[]
            {
                "GetColModel", "GetBoundRadius", "GetHeading", "SetPosition",
                "TransformFromObjectSpace"
            })
                Assert.True(typeof(CEntity).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CEntity." + name + " is missing");

            Assert.NotNull(typeof(CWeaponInfo).GetMethod("FindWeaponFireType",
                BindingFlags.Public | BindingFlags.Static));

            Assert.NotNull(typeof(CPhysical).GetProperty("CollisionList"));
            Assert.NotNull(typeof(CPhysical).GetProperty("MovingListNode"));
            Assert.NotNull(typeof(CPhysical).GetProperty("CollideExtra"));
            Assert.NotNull(typeof(CPhysical).GetProperty("PhysColliding"));
            Assert.NotNull(typeof(CPhysical).GetProperty("MoveFlags"));
            Assert.NotNull(typeof(CPhysical).GetProperty("CollFlags"));
            Assert.NotNull(typeof(CPhysical).GetProperty("LastCollType"));
            Assert.NotNull(typeof(CPhysical).GetProperty("ZoneLevel"));
        }

        [Fact]
        public void MatrixManagedMathUsesThePluginSdkFieldOrder()
        {
            IntPtr buffer = Marshal.AllocHGlobal(0x48);
            try
            {
                for (int i = 0; i < 0x48; i++)
                    Marshal.WriteByte(buffer, i, 0);
                var matrix = new CMatrix { BaseAddress = buffer.ToInt32() };

                // plugin-sdk: right 0x0, up (GetForward) 0x10, at (GetUp) 0x20, pos 0x30.
                Memory.WriteVector(buffer.ToInt32() + 0x00, new CVector(1, 0, 0));
                Memory.WriteVector(buffer.ToInt32() + 0x10, new CVector(0, 1, 0));
                Memory.WriteVector(buffer.ToInt32() + 0x20, new CVector(0, 0, 1));
                Memory.WriteVector(buffer.ToInt32() + 0x30, new CVector(10, 20, 30));

                Assert.Equal(new CVector(0, 1, 0), matrix.GetForward());
                Assert.Equal(new CVector(0, 0, 1), matrix.GetUp());
                Assert.Equal(new CVector(1, 0, 0), matrix.GetRight());
                Assert.Equal(new CVector(10, 20, 30), matrix.GetPosition());

                CVector point = matrix.TransformPoint(new CVector(2, 3, 4));
                Assert.Equal(12f, point.X);
                Assert.Equal(23f, point.Y);
                Assert.Equal(34f, point.Z);

                CVector vec = matrix.Multiply3x3(new CVector(2, 3, 4));
                Assert.Equal(2f, vec.X);
                Assert.Equal(3f, vec.Y);
                Assert.Equal(4f, vec.Z);

                matrix.Translate(1, -2, 3);
                Assert.Equal(new CVector(11, 18, 33), matrix.GetPosition());
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        [Fact]
        public void InvalidMatrixReturnsDefaultsWithoutCallingTheGame()
        {
            var matrix = new CMatrix { BaseAddress = 0 };
            Assert.Equal(default(CVector), matrix.TransformPoint(new CVector(1, 2, 3)));
            Assert.Equal(default(CVector), matrix.GetPosition());
            matrix.Translate(1, 2, 3);
            matrix.SetScale(2f);
            matrix.RotateX(1f);
        }
    }
}
