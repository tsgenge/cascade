using CascadeEsdm.Contracts.ValueObjects;

namespace CascadeEsdm.Contracts.Commands;

public interface ICommand
{
    Subject GetSubject(ICommandEnvelope envelope);
}
