using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ClutterHunt
{
    public static class EncryptedLevelReader
    {
        private const string KeyMaterial = "jr7TRB+Qf2GbboJ9mvhmmZFIyVjI2lZsG422LKIe//c+BXU0JiLB6wMFXBmlwvtsPleaYUAfRCF5IXnBxRwnjg==";
        private const int HeaderSize = 4;
        private const int IvSize = 16;
        private const int TagSize = 32;

        public static LevelDefinition Read(byte[] envelope)
        {
            if (envelope == null || envelope.Length < HeaderSize + IvSize * 2 + TagSize ||
                envelope[0] != 'C' || envelope[1] != 'H' || envelope[2] != 'L' || envelope[3] != 1)
                throw new InvalidDataException("Invalid level envelope.");

            var signedSize = envelope.Length - TagSize;
            var key = Convert.FromBase64String(KeyMaterial);
            using (var hmac = new HMACSHA256(new ArraySegment<byte>(key, 32, 32).ToArray()))
            {
                var expected = hmac.ComputeHash(envelope, 0, signedSize);
                if (!CryptographicOperations.FixedTimeEquals(expected, envelope.AsSpan(signedSize, TagSize)))
                    throw new InvalidDataException("Level authentication failed.");
            }

            using (var aes = Aes.Create())
            {
                aes.Key = new ArraySegment<byte>(key, 0, 32).ToArray();
                aes.IV = new ArraySegment<byte>(envelope, HeaderSize, IvSize).ToArray();
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                using (var decryptor = aes.CreateDecryptor())
                {
                    var offset = HeaderSize + IvSize;
                    var bytes = decryptor.TransformFinalBlock(envelope, offset, signedSize - offset);
                    try
                    {
                        var level = JsonUtility.FromJson<LevelDefinition>(Encoding.UTF8.GetString(bytes));
                        Validate(level);
                        return level;
                    }
                    finally
                    {
                        Array.Clear(bytes, 0, bytes.Length);
                    }
                }
            }
        }

        private static void Validate(LevelDefinition level)
        {
            if (level == null || string.IsNullOrWhiteSpace(level.title) || level.orders == null ||
                level.orders.Length == 0 || level.placements == null || level.placements.Length == 0 ||
                level.shapes == null || float.IsNaN(level.coverageThreshold) ||
                level.coverageThreshold < 0 || level.coverageThreshold > 1)
                throw new InvalidDataException("Invalid level definition.");

            var counts = new System.Collections.Generic.Dictionary<int, int>();
            foreach (var order in level.orders)
            {
                if (order == null || order.target <= 0 || string.IsNullOrWhiteSpace(order.label))
                    throw new InvalidDataException("Invalid order.");
                counts.TryGetValue(order.category, out var count);
                counts[order.category] = checked(count + order.target);
            }

            foreach (var placement in level.placements)
            {
                if (placement == null || placement.shape < 0 || placement.shape >= level.shapes.Length ||
                    placement.scale.x == 0 || placement.scale.y == 0)
                    throw new InvalidDataException("Invalid placement.");
                var shape = level.shapes[placement.shape];
                if (shape == null || string.IsNullOrEmpty(shape.sprite) || !HasOutline(shape) ||
                    !counts.TryGetValue(shape.category, out var count) || count <= 0)
                    throw new InvalidDataException("Invalid shape or order count.");
                counts[shape.category] = count - 1;
            }

            foreach (var count in counts.Values)
                if (count != 0)
                    throw new InvalidDataException("Orders do not match the board.");
        }

        private static bool HasOutline(LevelShape shape)
        {
            if (shape.rings == null || shape.rings.Length == 0)
                return shape.outline != null && shape.outline.Length >= 3;

            foreach (var ring in shape.rings)
                if (ring?.points == null || ring.points.Length < 3)
                    return false;

            return true;
        }
    }
}
