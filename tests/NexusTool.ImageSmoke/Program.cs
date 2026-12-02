using NexusTool;

string path = Path.Combine(Path.GetTempPath(), $"nexus-{Guid.NewGuid():N}.ppm");
try
{
    File.WriteAllText(path, "P3\n1 1\n255\n17 34 51\n");
    byte[] image = RawImage.LoadRawImages(path, 1).Single();

    if (image.Length != 640 * 48 * 4 ||
        image[0] != 17 || image[1] != 34 || image[2] != 51 || image[3] != 255)
    {
        throw new InvalidDataException("Expected a 640×48 RGBA image with the source color.");
    }
}
finally
{
    File.Delete(path);
}
