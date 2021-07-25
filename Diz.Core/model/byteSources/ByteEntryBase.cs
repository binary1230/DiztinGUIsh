using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Xml.Serialization;
using Diz.Core.util;
using JetBrains.Annotations;

namespace Diz.Core.model.byteSources
{
    // JUST holds the data. no graph traversal.
    public partial class ByteEntry : INotifyPropertyChangedExt
    {
        // TODO: without the memory optimization of on-demand Annotation creation on the fly,
        // this can be removed and regular object initialization handles this fine now.
        public ByteEntry(AnnotationCollection annotationsToAppend)
        {
            // during initialization, append in case other object initializers have added annotations
            // via the other properties
            AppendAnnotationsFrom(annotationsToAppend);
        }

        // future optimization: since we might have a lot of empty ByteEntry hanging around,
        // don't allocate this immediately,instead do it on-demand.
        // right now we're not doing that because it interacts badly with the serializer. 
        public AnnotationCollection Annotations
        {
            get => GetOrCreateAnnotationsList();
            [UsedImplicitly] 
            set
            {
                this.SetField(ref annotations, value);
            }
        }
        private AnnotationCollection annotations;

        // note: our thread safety isn't comprehensive in this project yet.
        // be careful with this if you're doing anything clever, especially writing.
        // TODO: instead of doing this, see if ConcurrentBag or similar classes for the container itself would work?
        public ReaderWriterLockSlim Lock => @lock ??= new ReaderWriterLockSlim();
        private ReaderWriterLockSlim @lock;
        
        // private int parentIndex;
        // private Storage<ByteEntry> parent;

        #region References to parent enclosures

        // helper
        // TODO: re-enable (get it working with serialization)
        // [XmlIgnore] public ByteSource ParentByteSource => Parent?.Parent;

        // real stuff
        // [XmlIgnore]
        // public int ParentIndex
        // {
        //     get => parentIndex;
        //     set => this.SetField(ref parentIndex, value);
        // }

        // [XmlIgnore]
        // public Storage<ByteEntry> Parent
        // {
        //     get => parent;
        //     set => this.SetField(ref parent, value);
        // }

        #endregion

        public AnnotationCollection GetOrCreateAnnotationsList() => 
            annotations ??= new AnnotationCollection();

        protected bool AnnotationsEffectivelyEqual(ByteEntry other) => 
            AnnotationCollection.EffectivelyEqual(Annotations, other?.Annotations);

        public T GetOneAnnotation<T>() where T : Annotation => Annotations?.GetOne<T>();
        public T GetOrCreateAnnotation<T>() where T : Annotation, new() => 
            GetOrCreateAnnotationsList().GetOrCreateOne<T>();
        public void AddAnnotation(Annotation newAnnotation) => GetOrCreateAnnotationsList().Add(newAnnotation);
        public void RemoveOneAnnotationIfExists<T>() where T : Annotation => Annotations?.RemoveOneIfExists<T>();
        
        public void ReplaceAnnotationsWith(AnnotationCollection itemsToReplaceWith)
        {
            Annotations?.Clear();
            AppendAnnotationsFrom(itemsToReplaceWith);
        }
        
        private void AppendAnnotationsFrom(IReadOnlyList<Annotation> itemsToAppend/*,bool overrideParentCheck = false*/)
        {
            if (itemsToAppend == null)
                return;

            GetOrCreateAnnotationsList();
            Annotations.CombineWith(itemsToAppend);
        }

        // really, use this only when doing graph building stuff.  
        public void AppendAnnotationsFrom(ByteEntry lowerPriorityByteEntry) => 
            AppendAnnotationsFrom(lowerPriorityByteEntry?.Annotations);

        #region Equality

        protected bool Equals(ByteEntry other)
        {
            // customized code, not auto-generated.
            return AnnotationsEffectivelyEqual(other);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != GetType()) return false;
            return Equals((ByteEntry) obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Annotations);
        }

        #endregion

        public ByteEntry() {}
        public event PropertyChangedEventHandler? PropertyChanged;
        public void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
