# Development environment for Unity C# scripts
FROM mcr.microsoft.com/dotnet/sdk:8.0-bookworm-slim

# Install common development tools
RUN apt-get update && apt-get install -y \
    curl \
    git \
    vim \
    nano \
    && rm -rf /var/lib/apt/lists/*

# Set working directory
WORKDIR /workspace

# Copy source files
COPY . .

# Default to bash shell for development
CMD ["/bin/bash"]