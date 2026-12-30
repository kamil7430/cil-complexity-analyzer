#:property PublishAot=false
var blocks = new List<byte[]>();
while (true)
{
    var block = new byte[1 << 20];
    Array.Fill(block, (byte)1);
    blocks.Add(block);
}
