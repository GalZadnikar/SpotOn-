using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// The king follows the skin: in the fruit skin King Cubert is King Ananas, a pineapple whose leaves are his
    /// crown (sprites in Resources/Skins/FruitKing*.png, same four layers and framing as the classic king, so he
    /// blinks, squashes and his crown wobbles the same way). Checked every time he starts to talk.
    /// </summary>
    public partial class TutorialCoach
    {
        public const string FruitKingName = "King Ananas";

        Image m_BodyImage, m_CrownImage;
        Sprite[] m_ClassicKing, m_FruitKing;
        bool m_FruitKingOn;

        void ApplyKingSkin()
        {
            if (m_KingBody == null || m_Crown == null || m_Eyes == null || m_EyesClosed == null) return;
            if (m_ClassicKing == null)
            {
                Transform square = m_KingBody.Find("Square");
                m_BodyImage = square != null ? square.GetComponent<Image>() : null;
                m_CrownImage = m_Crown.GetComponent<Image>();
                if (m_BodyImage == null || m_CrownImage == null) return;
                m_ClassicKing = new[] { m_BodyImage.sprite, m_Eyes.sprite, m_EyesClosed.sprite, m_CrownImage.sprite };
            }

            bool fruit = Skins.IsFruit;
            if (fruit && m_FruitKing == null)
            {
                m_FruitKing = new[]
                {
                    Resources.Load<Sprite>("Skins/FruitKingBody"), Resources.Load<Sprite>("Skins/FruitKingEyes"),
                    Resources.Load<Sprite>("Skins/FruitKingEyesClosed"), Resources.Load<Sprite>("Skins/FruitKingCrown")
                };
            }
            if (fruit)
                for (int i = 0; i < m_FruitKing.Length; i++)
                    if (m_FruitKing[i] == null) fruit = false;   // art missing: keep the classic king

            Sprite[] set = fruit ? m_FruitKing : m_ClassicKing;
            m_BodyImage.sprite = set[0];
            m_Eyes.sprite = set[1];
            m_EyesClosed.sprite = set[2];
            m_CrownImage.sprite = set[3];
            m_FruitKingOn = fruit;
            if (m_Bubble != null) m_Bubble.BindNameValue(fruit ? FruitKingName : Tutorials.KingName);
        }

        /// <summary>A tutorial line as this king says it (his own name).</summary>
        string SkinText(string text)
        {
            return m_FruitKingOn ? text.Replace(Tutorials.KingName, FruitKingName) : text;
        }
    }
}
