using Custodian;

namespace GuitarStore.Data;

/// <summary>Custodian's two ways of saying no, wherever they sit in an exception chain.</summary>
public static class Refusals
{
    public static Exception? Find(Exception? e)
    {
        for (; e is not null; e = e.InnerException)
        {
            if (e is PurposeViolationException or ProcessingContextMissingException)
            {
                return e;
            }
        }

        return null;
    }
}
