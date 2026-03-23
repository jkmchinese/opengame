namespace OpenGame.Platform.Input;

public interface IInputAdapter
{
    InputCommand? PollNext();
}
