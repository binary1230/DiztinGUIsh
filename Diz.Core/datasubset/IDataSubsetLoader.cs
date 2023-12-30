namespace Diz.Core.datasubset;

public interface IDataSubsetLoader<TRow, TItem>
{
    // provide a row (either retrieve from cache or make a new one, either way)
    TRow RowValueNeeded(int largeOffset, DataSubset<TRow, TItem> subset);
        
    void OnBigWindowChangeStart(DataSubset<TRow, TItem> subset);
    void OnBigWindowChangeFinished(DataSubset<TRow, TItem> subset);
}