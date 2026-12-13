using UnityEngine;

namespace HoursBetween
{
    public sealed class DiningSafe : MonoBehaviour
    {
        [Range(0, 999)] public int code = 417;
        public DiningHinge door;
        public DiningTarget[] dials;
        public DiningTarget submit, key;
        public TextMesh[] clueNumbers, readouts;
        [TextArea] public string wrongCode, openedMessage;

        readonly int[] digits = new int[3];
        public string Combination => code.ToString("D3");
        public bool Correct => digits[0] * 100 + digits[1] * 10 + digits[2] == code;

        public Transform hinge, lockPlate;
        public Transform[] dialRims;

        public void Initialize()
        {
            door.AttachParts();
            for (int i = 0; i < 3; i++) clueNumbers[i].text = Combination[i].ToString();
            ShowControls(false);
            key.gameObject.SetActive(false);
        }

        public void ShowControls(bool visible)
        {
            foreach (var label in readouts) label.gameObject.SetActive(visible);
            submit.gameObject.SetActive(visible);
        }

        public void Turn(int index)
        {
            ShowControls(true);
            digits[index] = (digits[index] + 1) % 10;
            readouts[index].text = digits[index].ToString();
        }
    }
}
