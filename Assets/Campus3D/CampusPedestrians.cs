using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
    /// <summary>Pedestrians move between destinations on the walkable campus grid.</summary>
    internal sealed class CampusPedestrians {
        sealed class Walker {
            public Transform Body;
            public CampusAvatar Avatar;
            public List<Vector3> Path;
            public int Node;
            public int Direction = 1;
            public float Speed;
            public float Wait;
        }

        readonly List<Walker> walkers = new List<Walker>();
        readonly GameObject root = new GameObject("Campus pedestrians");
        static readonly Color[] Outfits = {
            new Color(.47f,.16f,.24f), new Color(.19f,.34f,.27f), new Color(.59f,.35f,.08f),
            new Color(.31f,.22f,.49f), new Color(.13f,.37f,.44f)
        };

        public CampusPedestrians(CampusNavigation navigation) {
            for(int i=0;i<18;i++)
                Spawn(navigation,-10+i%5*5,-37+i/5*4,-9+i%4*6,28+i%4*3,i+8);
            Spawn(navigation, -24,-33,-30,8,0);
            Spawn(navigation,  26,-36, 20,7,1);
            Spawn(navigation, -12,-32, -9,17,2);
            Spawn(navigation,  13,-34, 11,18,3);
            Spawn(navigation, -31, -8,-15,14,4);
            Spawn(navigation,  35,  3, 15,18,5);
            Spawn(navigation,  -5, 27, -8,39,6);
            Spawn(navigation,   8, 26,  9,39,7);
        }

        void Spawn(CampusNavigation navigation, float x, float z, float toX, float toZ, int number) {
            var path = navigation.Path(new Vector3(x,0,z),new Vector3(toX,0,toZ));
            if (path.Count < 2) return;
            var person = new GameObject("Student walking " + (number + 1));
            person.layer = 2;
            person.transform.SetParent(root.transform, false);
            int start = Mathf.Min(path.Count - 2, number * 2);
            person.transform.position = path[start] + Vector3.up * .05f;
            var avatar = person.AddComponent<CampusAvatar>();
            avatar.Make(outfit: Outfits[number % Outfits.Length], variation: number+1);
            walkers.Add(new Walker { Body = person.transform, Avatar = avatar, Path = path, Node = start + 1,
                Speed = 1.45f + number % 4 * .16f, Wait = number % 3 * .7f });
        }

        public void Tick(float dt, Vector3 player) {
            foreach (var walker in walkers) {
                walker.Wait = Mathf.Max(0, walker.Wait - dt);
                if (walker.Wait > 0) { walker.Avatar.Animate(0,dt); continue; }
                Vector3 target = walker.Path[walker.Node] + Vector3.up * .05f;
                Vector3 difference = target - walker.Body.position;
                if (difference.sqrMagnitude < .008f) {
                    int next = walker.Node + walker.Direction;
                    if (next < 0 || next >= walker.Path.Count) {
                        walker.Direction *= -1;
                        walker.Wait = 2;
                    }
                    walker.Node += walker.Direction;
                    walker.Avatar.Animate(0,dt);
                    continue;
                }
                walker.Body.rotation = Quaternion.Slerp(walker.Body.rotation,Quaternion.LookRotation(difference),dt*10);
                float speed = walker.Speed;
                var towardsPlayer = player - walker.Body.position;
                if (towardsPlayer.sqrMagnitude < 1.5f && Vector3.Dot(towardsPlayer,difference)>0) speed *= .3f;
                walker.Body.position = Vector3.MoveTowards(walker.Body.position,target,dt*speed);
                walker.Avatar.Animate(speed,dt);
            }
        }

        public void Dispose() => Object.Destroy(root);
    }
}
