# API Contracts — Document Upload & Management

## Overview
This document lists proposed HTTP API endpoints for the document management feature. Blazor Server UI will use these endpoints where applicable.

## Endpoints

### POST /api/documents/upload
- Description: Upload one or more files with metadata.
- Request: multipart/form-data fields:
  - files: file[]
  - title (string) per file or array
  - description (string)
  - category (string)
  - associatedProjectId (int, optional)
  - tags (string[])
- Response: 200 OK with array of created Document DTOs or 4xx on validation error

### GET /api/documents/{id}
- Description: Get document metadata
- Response: Document DTO

### GET /api/documents/{id}/download
- Description: Download file stream (authorization enforced)
- Response: File stream with `Content-Type` set

### GET /api/documents/{id}/preview
- Description: Return inline preview for PDFs/images; else return download or 415

### PUT /api/documents/{id}
- Description: Update metadata (title, description, category, tags)
- Request: JSON body with fields to update
- Response: 200 OK with updated Document DTO

### POST /api/documents/{id}/replace
- Description: Replace underlying file; multipart/form-data with new file
- Response: 200 OK

### DELETE /api/documents/{id}
- Description: Permanently delete document (authorization enforced)
- Response: 204 No Content

### POST /api/documents/{id}/share
- Description: Share document with user/team
- Request: JSON { sharedWithUserId?, sharedWithTeamId? }
- Response: 200 OK with share record

### GET /api/documents/search?q=...&category=...&projectId=...&page=...
- Description: Search documents; only returns authorized items
- Response: paginated Document DTOs

## DTO: Document
- DocumentId, Title, Description, Category, Tags, UploaderId, UploadDateTime, FileSize, ContentType, FilePath, AssociatedProjectId

## Security
- All endpoints require authentication
- Authorization: check project membership / owner / role-based permissions
- Downloads and previews served by protected endpoints only (not static files)

