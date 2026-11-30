namespace DS.Domain
{
    public enum FileStorageProvider
    {
        Local,
        S3,
    }

    public class S3StorageSettings
    {
        public string ServiceUrl { get; set; }
        public string Region { get; set; }
        public string Bucket { get; set; }
        public string AccessKey { get; set; }
        public string SecretKey { get; set; }
        public bool ForcePathStyle { get; set; } = true;
    }
}
