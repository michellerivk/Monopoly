public interface IBoardSpaceInteractionSink
{
    void Enter(PropertyDefinitionSO property);

    // The pointer itself moved over this space. Enter can also mean that the space moved under the pointer.
    void Move(PropertyDefinitionSO property);

    void Exit(PropertyDefinitionSO property);
    void Click(PropertyDefinitionSO property);
}
