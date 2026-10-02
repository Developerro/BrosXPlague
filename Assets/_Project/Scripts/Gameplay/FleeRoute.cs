using System.Collections.Generic;
using UnityEngine;
using Plague.Core;

namespace Plague.Gameplay
{
    // Rota de fuga ate uma zona: linhas de waypoints percorridas em ordem
    public class FleeRoute : MonoBehaviour
    {
        private static readonly List<FleeRoute> all = new List<FleeRoute>();

        [SerializeField] private ZoneType destination;
        [SerializeField] private DeliveryZone zone;
        [SerializeField] private Transform[] lines; // filhos de cada linha = waypoints, em ordem
        [SerializeField] private Color gizmoColor = Color.yellow;

        public DeliveryZone Zone => zone;

        private void OnEnable()
        {
            all.Add(this);
        }

        private void OnDisable()
        {
            all.Remove(this);
        }

        public static FleeRoute Get(ZoneType zoneType)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].destination == zoneType)
                    return all[i];
            }
            return null;
        }

        // Comeca no waypoint mais perto da primeira linha; depois so vizinhos
        public List<Vector3> BuildPath(Vector3 from)
        {
            List<Vector3> path = new List<Vector3>(lines.Length);
            if (lines.Length == 0) return path;

            int index = ClosestIndex(lines[0], from);
            path.Add(lines[0].GetChild(index).position);

            for (int i = 1; i < lines.Length; i++)
            {
                Transform line = lines[i];
                index = Mathf.Clamp(index + Random.Range(-1, 2), 0, line.childCount - 1);
                path.Add(line.GetChild(index).position);
            }

            return path;
        }

        private static int ClosestIndex(Transform line, Vector3 from)
        {
            int best = 0;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < line.childCount; i++)
            {
                float distance = (line.GetChild(i).position - from).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }

        // Desenha os waypoints e os caminhos possiveis na Scene
        private void OnDrawGizmos()
        {
            if (lines == null) return;

            Gizmos.color = gizmoColor;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] == null) continue;

                for (int j = 0; j < lines[i].childCount; j++)
                {
                    Vector3 point = lines[i].GetChild(j).position;
                    Gizmos.DrawWireSphere(point, 0.15f);

                    if (i + 1 >= lines.Length || lines[i + 1] == null) continue;

                    Transform next = lines[i + 1];
                    for (int k = j - 1; k <= j + 1; k++)
                    {
                        if (k >= 0 && k < next.childCount)
                            Gizmos.DrawLine(point, next.GetChild(k).position);
                    }
                }
            }
        }
    }
}