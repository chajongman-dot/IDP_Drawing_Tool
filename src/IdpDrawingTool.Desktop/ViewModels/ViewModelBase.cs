using CommunityToolkit.Mvvm.ComponentModel;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 언어가 바뀌면 <c>PropertyChanged("")</c>를 내서 화면이 모든 속성을 다시 읽게 한다(<c>=&gt;</c> 속성식이 새 문구를 낸다).
/// 구독은 약한 참조라 ViewModel이 해제를 막지 않는다. 문구를 값으로 쥐는 ViewModel은 <see cref="OnLanguageChanged"/>를 덮어 다시 만든다.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    protected ViewModelBase()
    {
        LanguageNotifier.Register(this);
    }

    internal void OnLanguageChanged()
    {
        OnLanguageChangedCore();
        OnPropertyChanged(string.Empty);
    }

    /// <summary>언어가 바뀐 직후(조회표 교체 뒤, 통지 전). 값으로 쥔 문구를 다시 만든다.</summary>
    protected virtual void OnLanguageChangedCore()
    {
    }
}
