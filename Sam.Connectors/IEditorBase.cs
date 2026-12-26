namespace Sam.Connectors;

public interface IEditorBase<T> where T : ConnectionModelBase
{
	T Model { get; set; }

	void Construct(T source);
}
