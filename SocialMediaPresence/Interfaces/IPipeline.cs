using SocialMediaPresence.Models;

namespace SocialMediaPresence.Interfaces;

public interface IPipeline
{
    string Name { get; }
    Task<PipelineResult> ExecuteAsync();
}

