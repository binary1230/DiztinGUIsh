namespace Diz.Core.datasubset
{
    public class DataSubsetSimpleLoader<TRow, TItem> : IDataSubsetLoader<TRow, TItem> where TRow : new()
    {
        // no caching, just create a new row as needed each time
        // if performance is an issue, use another strategy.
        public TRow RowValueNeeded(int largeOffset, DataSubset<TRow, TItem> subset)
        {
            TRow newRow = new();

            PopulateRow?.Invoke(ref newRow, largeOffset);

            return newRow;
        }
        
        public delegate void PopulateNewlyCreatedRow(ref TRow newlyCreatedRow, int largeIndex);

        public PopulateNewlyCreatedRow PopulateRow { get; set; }

        public void OnBigWindowChangeStart(DataSubset<TRow, TItem> subset) {}
        public void OnBigWindowChangeFinished(DataSubset<TRow, TItem> subset) {}
    }
}