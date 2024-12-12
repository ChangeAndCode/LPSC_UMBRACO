#!/bin/bash

# Function to check if a process is running on a port
check_port() {
    local port=$1
    if lsof -i :$port > /dev/null; then
        echo "Port $port is already in use. Please free up the port and try again."
        exit 1
    fi
}

# Check commonly used ports
check_port 3000  # Default Next.js port
check_port 5000  # Common Umbraco port

# Function to handle cleanup on script termination
cleanup() {
    echo "Shutting down all processes..."
    kill $(jobs -p) 2>/dev/null
    exit 0
}

# Set up cleanup trap
trap cleanup EXIT INT TERM

echo "Starting Next.js and Umbraco projects..."

# Start Next.js project
cd lpsc-front
echo "Starting Next.js project..."
npm run dev &

# Start Umbraco project
cd ../umbraco/LPSC.UmbracoHeadless
echo "Starting Umbraco project..."
dotnet run &

# Keep the script running and show all output
wait