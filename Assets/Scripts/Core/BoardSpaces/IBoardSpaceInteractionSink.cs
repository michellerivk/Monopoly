public interface IBoardSpaceInteractionSink
{
    void Enter(PropertyDefinitionSO property);
    void Exit(PropertyDefinitionSO property);
    void Click(PropertyDefinitionSO property);
}
