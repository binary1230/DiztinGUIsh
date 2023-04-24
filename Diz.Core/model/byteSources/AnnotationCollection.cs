using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using Diz.Core.Interfaces;
using Diz.Core.util;

namespace Diz.Core.model.byteSources
{
    public class AnnotationCollection<T> : 
        ParentAwareObservableCollection<ByteEntry, T>
        where T : IAnnotation, IParentAware<ByteEntry>, INotifyPropertyChanged
    {
        [XmlIgnore] public bool EnforcePolicy { get; set; } = true;
        
        public TDesired GetOne<TDesired>() where TDesired : T, new()
        {
            return this.SingleOrDefaultOfType<TDesired, T>();
        }

        public TDesired GetOrCreateOne<TDesired>() where TDesired : T, new()
        {
            var existing = GetOne<TDesired>();
            if (existing != null)
                return existing;

            var newItem = new TDesired();

            Add(newItem);
            return newItem;
        }
        
        public void RemoveOneIfExists<TDesired>() where TDesired : T, new()
        {
            var existing = GetOne<TDesired>(); // TODO: check something... will this auto-create, and if so will it never return null?
            if (existing != null)
                Remove(existing);
        }

        #region Equality

        public bool EffectivelyEquals(AnnotationCollection<T> other)
        {
            if (other == null)
                return Count == 0;

            return Count == other.Count && 
                   GetEnumeratorSortByAnnotationType()
                       .SequenceEqual(other.GetEnumeratorSortByAnnotationType());
        }

        // "Effectively Equal" means null list and zero-length list are equal.
        // this is not used by the normal Equals() function and must be invoked explicitly by client code
        public static bool EffectivelyEqual(AnnotationCollection<T> item1, AnnotationCollection<T> item2)
        {
            if (Util.BothListsNullOrContainNoItems(item1, item2))
                return true;
            
            return item1?.EffectivelyEquals(item2) ?? false;
        }

        public IEnumerable<T> GetEnumeratorSortByAnnotationType()
        {
            return this.OrderBy(x => x.GetType().GUID).ThenBy(x => x);
        }
        #endregion

        public void CombineWith(IReadOnlyList<T> itemsToAddIn)
        {
            if (itemsToAddIn == null)
                return;
            
            // we're going to make a copy of ourselves in order to allow no modifications in case of an exception.
            // last step will actually replace the list.
            var copyOfExistingToAddTo = this.Select(x => x).ToList();
            
            foreach (var newItem in itemsToAddIn)
            {
                AppendIfPolicyAllows(copyOfExistingToAddTo, newItem);
            }
            
            // everything is good, so go ahead and modify the original list now
            Clear();
            this.AddRange(copyOfExistingToAddTo);
        }

        private void AppendIfPolicyAllows(ICollection<T> copyOfExistingToAddTo, T newItem)
        {
            if (!DontSetParentOnCollectionItems)
                throw new InvalidOperationException("DontSetParentOnCollectionItems must be true to aggregate annotations");
            
            if (VerifyAllowedToAppend(copyOfExistingToAddTo, newItem))
                copyOfExistingToAddTo.Add(newItem);
        }

        public bool VerifyAllowedToAppend(IEnumerable<T> copyOfExistingToAddTo, T newItem)
        {
            if (newItem == null) 
                return false;
            
            return !EnforcePolicy || IsAppendAllowed(copyOfExistingToAddTo, newItem);
        }

        public bool VerifyAllowedToAppend(T newItem) => 
            IsAppendAllowed(this, newItem);

         public enum AnnotationAppendPolicy
        {
            Allowed,
            ShouldIgnore,
            NotAllowed,
        }

        public static bool IsAppendAllowed(IEnumerable<T> copyOfExistingToAddTo, T newItem)
        {
            // someday, this should go in an external class and be able to be messed with.
            
            return ComputeAppendPolicyFor(copyOfExistingToAddTo, newItem) switch
            {
                AnnotationAppendPolicy.Allowed => true,
                AnnotationAppendPolicy.ShouldIgnore => false,
                AnnotationAppendPolicy.NotAllowed => throw new InvalidDataException(
                    "Found multiple annotations of same type when we required to find exactly 0 or 1"),
                _ => throw new InvalidDataException("Unknown append policy")
            };
        }

        private static AnnotationAppendPolicy ComputeAppendPolicyFor(IEnumerable<T> copyOfExistingToAddTo, T newAnnotation)
        {
            var existing = (T)copyOfExistingToAddTo?.SingleOrDefaultOfType(newAnnotation.GetType());
            return existing == null ? AnnotationAppendPolicy.Allowed : GetPolicyIfExisting(newAnnotation, existing);
        }
        
        private static AnnotationAppendPolicy GetPolicyIfExisting(T wantToAddAnnotation, T alreadyExisting)
        {
            Debug.Assert(wantToAddAnnotation.GetType() == alreadyExisting.GetType());
            
            // if our existing annotation list contains a ByteAnnotation already,
            // it's not an error BUT we will ignore this candidate byte
            if (wantToAddAnnotation is ByteAnnotation && alreadyExisting is ByteAnnotation)
                return AnnotationAppendPolicy.ShouldIgnore;

            // any other type of duplicate? right now, don't allow it.
            // (in the future, we could do smarter things or allow multiples of certain types/etc.
            //  for now, we disallow it)
            return AnnotationAppendPolicy.NotAllowed;
        }
        
        private void ThrowIfNotAllowedToAppend(IEnumerable<T> copyOfExistingToAddTo, T newItem)
        {
            if (!VerifyAllowedToAppend(copyOfExistingToAddTo, newItem))
                throw new InvalidDataException(
                    "Found multiple annotations of same type when we required to find exactly 0 or 1");
        }
        
        // adds
        protected override void InsertItem(int index, T item)
        {
            var copy = Items.ToList();
            ThrowIfNotAllowedToAppend(copy, item);
            base.InsertItem(index, item);
        }

        // replaces
        protected override void SetItem(int index, T item)
        {
            ThrowIfNotAllowedToReplace(index, item);
            base.SetItem(index, item);
        }

        private void ThrowIfNotAllowedToReplace(int index, T item)
        {
            Debug.Assert(index >= 0 && index < Items.Count);
            var itemsCopy = Items.ToList();
            itemsCopy.RemoveAt(index);
            ThrowIfNotAllowedToAppend(itemsCopy, item);
        }
    }

    // public static class AnnotationCollectionPolicy
    // {
    //    
    // }
}