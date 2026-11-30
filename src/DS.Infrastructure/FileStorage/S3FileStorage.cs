using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using DS.Application.FileStorage;
using DS.Domain;
using Microsoft.Extensions.Options;

namespace DS.Infrastructure.FileStorage
{
    public class S3FileStorage(IAmazonS3 client, IOptions<DSSettings> options) : IFileStorage
    {
        private readonly string bucket = options.Value.S3.Bucket;

        public async Task WriteAsync(string key, Stream content, CancellationToken cancellationToken = default)
        {
            var objectKey = Validate(key);
            if (content.CanSeek)
            {
                await PutAsync(objectKey, content, cancellationToken);
                return;
            }

            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            buffer.Position = 0;
            await PutAsync(objectKey, buffer, cancellationToken);
        }

        public async Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await client.GetObjectAsync(bucket, Validate(key), cancellationToken);

                return response.ResponseStream;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                throw new FileNotFoundException($"Filen findes ikke i lageret: {key}", key, ex);
            }
        }

        public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        {
            try
            {
                await client.GetObjectMetadataAsync(bucket, Validate(key), cancellationToken);

                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
        }

        public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            await client.DeleteObjectAsync(bucket, Validate(key), cancellationToken);
        }

        private async Task PutAsync(string key, Stream content, CancellationToken cancellationToken)
        {
            var request = new PutObjectRequest
            {
                BucketName = bucket,
                Key = key,
                InputStream = content,
                AutoCloseStream = false,
            };

            await client.PutObjectAsync(request, cancellationToken);
        }

        private static string Validate(string key)
        {
            // Nøglen skal være relativ uden ".." eller "\", så den betyder det samme på lokal disk og i S3.
            if (string.IsNullOrWhiteSpace(key)
                || key.StartsWith('/')
                || key.Contains('\\')
                || key.Split('/').Any(segment => segment is "" or "." or ".."))
            {
                throw new InvalidOperationException($"Ugyldig lagerstienøgle: {key}");
            }

            return key;
        }
    }
}
