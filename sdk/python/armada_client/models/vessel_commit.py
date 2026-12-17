from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.git_changed_file import GitChangedFile


T = TypeVar("T", bound="VesselCommit")

_WIRE_NAMES = camel_names(
    "Sha",
    "ShortSha",
    "Subject",
    "Body",
    "AuthorName",
    "AuthorEmail",
    "AuthoredUtc",
    "CommitterName",
    "CommitterEmail",
    "CommittedUtc",
    "ParentShas",
    "ParentCount",
    "IsMerge",
    "FilesChanged",
    "AddedLines",
    "DeletedLines",
    "Files",
    "FilesTruncated",
)


@_attrs_define
class VesselCommit:
    """
    Attributes:
        sha (str):
        short_sha (str):
        subject (str):
        body (str):
        author_name (str):
        author_email (str):
        authored_utc (datetime.datetime):
        committer_name (str):
        committer_email (str):
        committed_utc (datetime.datetime):
        parent_shas (list[str]):
        parent_count (int):
        is_merge (bool):
        files_changed (int):
        added_lines (int):
        deleted_lines (int):
        files (list[GitChangedFile]):
        files_truncated (bool):
    """

    sha: str
    short_sha: str
    subject: str
    body: str
    author_name: str
    author_email: str
    authored_utc: datetime.datetime
    committer_name: str
    committer_email: str
    committed_utc: datetime.datetime
    parent_shas: list[str]
    parent_count: int
    is_merge: bool
    files_changed: int
    added_lines: int
    deleted_lines: int
    files: list[GitChangedFile]
    files_truncated: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        sha = self.sha

        short_sha = self.short_sha

        subject = self.subject

        body = self.body

        author_name = self.author_name

        author_email = self.author_email

        authored_utc = utc_text(self.authored_utc)

        committer_name = self.committer_name

        committer_email = self.committer_email

        committed_utc = utc_text(self.committed_utc)

        parent_shas = self.parent_shas

        parent_count = self.parent_count

        is_merge = self.is_merge

        files_changed = self.files_changed

        added_lines = self.added_lines

        deleted_lines = self.deleted_lines

        files = []
        for files_item_data in self.files:
            files_item = files_item_data.to_dict()
            files.append(files_item)

        files_truncated = self.files_truncated

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Sha": sha,
                "ShortSha": short_sha,
                "Subject": subject,
                "Body": body,
                "AuthorName": author_name,
                "AuthorEmail": author_email,
                "AuthoredUtc": authored_utc,
                "CommitterName": committer_name,
                "CommitterEmail": committer_email,
                "CommittedUtc": committed_utc,
                "ParentShas": parent_shas,
                "ParentCount": parent_count,
                "IsMerge": is_merge,
                "FilesChanged": files_changed,
                "AddedLines": added_lines,
                "DeletedLines": deleted_lines,
                "Files": files,
                "FilesTruncated": files_truncated,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.git_changed_file import GitChangedFile  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        sha = d.pop("Sha")

        short_sha = d.pop("ShortSha")

        subject = d.pop("Subject")

        body = d.pop("Body")

        author_name = d.pop("AuthorName")

        author_email = d.pop("AuthorEmail")

        authored_utc = datetime.datetime.fromisoformat(d.pop("AuthoredUtc"))

        committer_name = d.pop("CommitterName")

        committer_email = d.pop("CommitterEmail")

        committed_utc = datetime.datetime.fromisoformat(d.pop("CommittedUtc"))

        parent_shas = cast(list[str], d.pop("ParentShas"))

        parent_count = d.pop("ParentCount")

        is_merge = d.pop("IsMerge")

        files_changed = d.pop("FilesChanged")

        added_lines = d.pop("AddedLines")

        deleted_lines = d.pop("DeletedLines")

        files = []
        _files = d.pop("Files")
        for files_item_data in _files:
            files_item = GitChangedFile.from_dict(files_item_data)

            files.append(files_item)

        files_truncated = d.pop("FilesTruncated")

        vessel_commit = cls(
            sha=sha,
            short_sha=short_sha,
            subject=subject,
            body=body,
            author_name=author_name,
            author_email=author_email,
            authored_utc=authored_utc,
            committer_name=committer_name,
            committer_email=committer_email,
            committed_utc=committed_utc,
            parent_shas=parent_shas,
            parent_count=parent_count,
            is_merge=is_merge,
            files_changed=files_changed,
            added_lines=added_lines,
            deleted_lines=deleted_lines,
            files=files,
            files_truncated=files_truncated,
        )

        vessel_commit.additional_properties = d
        return vessel_commit

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
