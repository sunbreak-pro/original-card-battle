// The name and the icon of each enemy of a frame (battle-visual-v1 §4.2, §4.5): the icon is the face of the picture its
// figure wears, cut out of FigureArtShelf's standing picture, so a new enemy's needs no picture of its own.
using System.Collections.Generic;
using Depiction;
using Trial.Geometry;
using Trial.Kit;
using UnityEngine;

namespace Trial.Battle
{
    public static class EnemyFaces
    {
        /// <summary>One for each of `enemies`, by unit. An entry without a unit has an empty one.</summary>
        public static OcbFace[] Of(IReadOnlyList<EnemyFrame> enemies)
        {
            var ids = new List<string>();
            if (enemies != null) foreach (EnemyFrame e in enemies) ids.Add(e?.Unit?.ArtId);
            string[] names = EnemyNames.Of(ids);
            var faces = new OcbFace[ids.Count];
            for (int k = 0; k < faces.Length; k++) faces[k] = FaceOf(ids, k, names[k]);
            return faces;
        }

        private static OcbFace FaceOf(IReadOnlyList<string> ids, int k, string name)
        {
            string worn = FigureTwin.PictureOf(ids, k);
            Sprite art = FigureArtShelf.IdleOf(worn);
            if (!art)
            {
                worn = ids[k];
                art = FigureArtShelf.IdleOf(worn);
            }
            if (!art) return new OcbFace { Name = name };
            ArtRect c = ArtStand.FaceOf(worn, art.rect.width, art.rect.height);
            return new OcbFace { Name = name, Art = art, Crop = new RectF(c.X, c.Y, c.W, c.H) };
        }
    }
}
