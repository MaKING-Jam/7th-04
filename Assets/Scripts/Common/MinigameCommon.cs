/// <summary>미니게임 공통: 데모 녹화기가 "끝났는지"를 확인할 때 쓴다</summary>
public interface IMinigame
{
    bool IsFinished { get; }
}

/// <summary>데모 녹화 메뉴가 켜는 자동 플레이 스위치 (모든 미니게임 공통)</summary>
public static class DemoMode
{
    public static bool AutoPlay;
}
