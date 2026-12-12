using ACadSharp;
using IdpDrawingTool.Dwg;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>쓰기 실패·손상 쓰기를 흉내 내는 시험용 쓰기 장치.</summary>
internal sealed class FailingWriter : IDocumentWriter
{
    public int FailTimes { get; set; }

    /// <summary>true 면 예외 대신 쓰레기 파일을 남긴다(재읽기 검증이 잡아야 한다).</summary>
    public bool WriteGarbage { get; set; }

    public int Calls { get; private set; }

    public void Write(CadDocument document, string path)
    {
        Calls++;
        if (FailTimes > 0)
        {
            FailTimes--;
            if (WriteGarbage)
            {
                File.WriteAllBytes(path, [.. System.Text.Encoding.ASCII.GetBytes("AC1032"), .. new byte[100]]);
                return;
            }

            File.WriteAllText(path, "partial");
            throw new IOException("disk full (simulated)");
        }

        new DefaultDocumentWriter().Write(document, path);
    }
}

internal sealed class ThrowingAdder : IEntityAdder
{
    public int Calls { get; private set; }

    public void Add(CadDocument document, ACadSharp.Entities.Entity entity)
    {
        Calls++;
        throw new ArgumentException("An item with the same key has already been added (simulated)");
    }
}

/// <summary>쓰기를 평소대로 하되 어느 스레드에서 불렸는지, 쓰기 직전에 할 일(취소 등)을 남긴다.</summary>
internal sealed class ProbeWriter : IDocumentWriter
{
    public int ThreadId { get; private set; }

    public Action? BeforeWrite { get; set; }

    public void Write(CadDocument document, string path)
    {
        ThreadId = Environment.CurrentManagedThreadId;
        BeforeWrite?.Invoke();
        new DefaultDocumentWriter().Write(document, path);
    }
}

/// <summary>다른(객체가 모자란) 문서를 대신 쓰는 장치. 쓴 뒤 객체가 사라지는 경우를 흉내 낸다(재읽기 객체 수 검증).</summary>
internal sealed class DroppingWriter : IDocumentWriter
{
    public int DropTimes { get; set; } = 1;

    public void Write(CadDocument document, string path)
    {
        if (DropTimes > 0)
        {
            DropTimes--;
            Fixtures.Write(Fixtures.Basic(perKind: 1), path);
            return;
        }

        new DefaultDocumentWriter().Write(document, path);
    }
}

/// <summary>하나의 전용 스레드에서만 계속(await 이후 포함)을 실행하는 문맥. UI 스레드 대역.</summary>
internal sealed class SingleThreadContext : SynchronizationContext, IDisposable
{
    private readonly System.Collections.Concurrent.BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = [];
    private readonly Thread _thread;

    public SingleThreadContext()
    {
        _thread = new Thread(Loop) { IsBackground = true };
        _thread.Start();
        ThreadId = _thread.ManagedThreadId;
    }

    public int ThreadId { get; }

    public override void Post(SendOrPostCallback d, object? state) => _queue.Add((d, state));

    public Task<T> Run<T>(Func<Task<T>> work)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(
            async _ =>
            {
                try
                {
                    tcs.SetResult(await work());
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            },
            null);
        return tcs.Task;
    }

    public void Dispose()
    {
        _queue.CompleteAdding();
        _thread.Join();
    }

    private void Loop()
    {
        SetSynchronizationContext(this);
        foreach (var (callback, state) in _queue.GetConsumingEnumerable())
        {
            callback(state);
        }
    }
}
