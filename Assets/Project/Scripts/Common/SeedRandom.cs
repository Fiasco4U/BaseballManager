public class SeedRandom
{
    uint state;

    public SeedRandom(int seed)
    {
        state = (uint)seed * 2654435761u ^ 0x9E3779B9u;

        if (state == 0)
        {
            state = 1;
        }

        for (int i = 0; i < 4; i++)
        {
            Next();
        }
    }

    public uint GetState()
    {
        return state;
    }

    public void SetState(uint state)
    {
        this.state = state;
    }

    public float GetFloat()
    {
        Next();

        return (state >> 8) / 16777216f;
    }

    public int GetInt(int count)
    {
        Next();

        return (int)((state >> 8) % (uint)count);
    }

    public int GetRange(int min, int max)
    {
        return min + GetInt(max - min + 1);
    }

    void Next()
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
    }
}
