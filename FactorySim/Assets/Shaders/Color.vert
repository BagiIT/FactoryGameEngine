#version 330 core

layout(location = 0) in vec2 aPosition;

uniform mat4 uViewProjection;

uniform vec2 uPosition;
uniform vec2 uSize;

void main()
{
    vec2 worldPosition = aPosition * uSize + uPosition;
    
    gl_Position = uViewProjection * vec4(worldPosition, 0.0, 1.0);
}