namespace SliceRush.Core
{
    /// <summary>
    /// Implemented by a pooled object's root component to reset itself. The pool calls these hooks
    /// and nothing else touches the object's state between uses.
    /// </summary>
    public interface IPoolable
    {
        /// <summary>
        /// Called by <see cref="ObjectPool{T}.Get"/> after the object has been activated. Put the object
        /// back into its starting state here: a pooled object still holds whatever its last use left behind.
        /// </summary>
        void OnGet();

        /// <summary>
        /// Called by <see cref="ObjectPool{T}.Release"/> before the object is deactivated. Stop anything
        /// that must not carry on while the object is idle.
        /// </summary>
        void OnRelease();
    }
}
