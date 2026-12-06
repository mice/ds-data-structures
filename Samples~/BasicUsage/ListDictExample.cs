using DS.Collections;

namespace DS.Samples
{
    public static class ListDictExample
    {
        public static int GetPotionCount()
        {
            var inventory = new ListDict<string, int>();
            inventory.Add("potion", 3);
            return inventory["potion"];
        }
    }
}
