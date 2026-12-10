using System;
using System.Buffers.Binary;
using DotrModdingTool2IMGUI;

namespace GameplayPatches {
  public class Patch
  {
    protected DataAccess dataAccess {
      get { 
        return DataAccess.Instance;
      }
    }


    /// Turns MIPS instruction words into the bytes written to the ISO. PS2 code is little-endian.
    protected static byte[] ToBytes(uint[] words)
    {
      byte[] bytes = new byte[words.Length * 4];
      for (int i = 0; i < words.Length; i++)
      {
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4), words[i]);
      }
      return bytes;
    }

    public void ApplyOrRemove(bool apply)
    {
      if (apply)
      {
        Apply();
      }
      else
      {
        Remove();
      }
    }

    public virtual bool IsApplied()
    {
      throw new NotImplementedException();
    }

    protected virtual void Apply()
    {
      throw new NotImplementedException();
    }

    protected virtual void Remove()
    {
      throw new NotImplementedException();
    }
  }
}
