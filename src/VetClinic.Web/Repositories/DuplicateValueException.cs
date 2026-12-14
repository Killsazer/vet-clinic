namespace VetClinic.Web.Repositories;

/// <summary>Thrown when saving would break a unique index (e.g. two requests add the same phone at once).</summary>
public class DuplicateValueException : Exception
{
    public DuplicateValueException(Exception inner) : base("A unique value already exists.", inner)
    {
    }
}
