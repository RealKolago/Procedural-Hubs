using System.Collections.Generic;

namespace ProceduralHubs.Multi
{
    // Store both sides because tab and selection changes between edits are free.
    internal sealed class DraftHistory<T>
    {
        private struct Edit { internal T Before,After; internal string Name; }
        private readonly List<Edit> entries=new List<Edit>();
        private readonly int limit;
        internal int Cursor { get; private set; }
        internal int Count => entries.Count;
        internal string Title(int step) => step==0 ? "Initial draft" : entries[step-1].Name;
        internal DraftHistory(int limit) { this.limit=System.Math.Max(1,System.Math.Min(1000,limit)); }

        internal void Push(T before,T after,string name)
        {
            if(Cursor<Count) entries.RemoveRange(Cursor,Count-Cursor);
            if(Count==limit) entries.RemoveAt(0);
            entries.Add(new Edit {Before=before,After=after,Name=name});
            Cursor=Count;
        }

        internal T Move(int step)
        {
            if(step<0 || step>Count || step==Cursor) throw new System.ArgumentOutOfRangeException();
            var value=step<Cursor ? entries[step].Before : entries[step-1].After;
            Cursor=step;
            return value;
        }
    }
}
