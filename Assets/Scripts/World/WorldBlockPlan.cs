using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // On the top object of every block prefab in Assets/World/Blocks. x is east, z is north, the middle of the block is (0, 0, 0).
    public sealed class WorldBlockPlan : MonoBehaviour
    {
        [Tooltip("Covered ground in metres: x and y are the south-west corner.")]
        public Rect area = new Rect(-40f, -40f, 80f, 80f);
        [Tooltip("Sides that end in the middle of a street: south, east, north, west.")]
        public bool[] street = { true, true, true, true };
        [Tooltip("Place in the picture of the city from above (Assets/World/Baked/CityFar.png), in fields of 80 x 80 m. The picture has 8 fields in a row.")]
        public int pictureField;
        [Tooltip("Fields of the picture from west to east and from south to north. Large areas use fewer details.")]
        public int fieldsWide = 1, fieldsHigh = 1;

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(area.center.x, 0f, area.center.y), new Vector3(area.width, 0.1f, area.height));
        }
    }
}
