using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    public static class PartialSoftBodyPins
    {
        /// <summary>Holds a painted body at its anchor and restores its original type on release.</summary>
        public static void UpdateBody(Rigidbody2D body, Vector2 anchor, bool pinned, ref RigidbodyType2D? originalType)
        {
            if (pinned)
            {
                if (!originalType.HasValue)
                {
                    originalType = body.bodyType;
                    if (body.bodyType != RigidbodyType2D.Static)
                    {
                        body.linearVelocity = Vector2.zero;
                        body.angularVelocity = 0f;
                    }
                    body.bodyType = RigidbodyType2D.Kinematic;
                }
                if (body.position != anchor)
                    body.position = anchor;

                // Keep the parented Transform in sync as well; Unity reads it before stepping kinematic bodies.
                Vector3 world = body.transform.position;
                if ((Vector2)world != anchor)
                    body.transform.position = new Vector3(anchor.x, anchor.y, world.z);
            }
            else if (originalType.HasValue)
            {
                body.bodyType = originalType.Value;
                originalType = null;
            }
        }

        /// <summary>Finds the strongest handle in a vertex's baked map.</summary>
        public static int StrongestOwner(float[,] weights, int vertex)
        {
            int owner = -1;
            float strongest = 0f;
            for (int handle = 0; handle < weights.GetLength(1); handle++)
            {
                float weight = weights[vertex, handle];
                if (weight <= strongest) continue;
                strongest = weight;
                owner = handle;
            }
            return owner;
        }

        /// <summary>Restores a vertex if its strongest handle is a painted ring point.</summary>
        public static Vector3 PinVertex(Vector3 deformed, Vector3 rest, int owner, bool[] frozen, Vector3[] anchorOffsets)
        {
            if (owner < 0 || owner >= frozen.Length || !frozen[owner]) return deformed;
            return anchorOffsets == null ? rest : rest + anchorOffsets[owner];
        }
    }
}
