from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="GitHubPullRequestDetail")

_WIRE_NAMES = camel_names(
    "Repository",
    "Number",
    "Url",
    "Title",
    "State",
    "IsDraft",
    "IsMerged",
    "ReviewStatus",
    "BaseRefName",
    "HeadRefName",
    "RequestedReviewers",
    "RequestedReviewerCount",
    "Labels",
    "LabelCount",
    "ChangedFiles",
    "Additions",
    "Deletions",
    "CommitCount",
    "ReviewCount",
    "CommentCount",
    "CheckCount",
    "ReviewStatusComplete",
    "MissionId",
    "Body",
    "MergeableState",
    "HeadSha",
    "AuthorLogin",
    "MergedByLogin",
    "CreatedUtc",
    "UpdatedUtc",
    "MergedUtc",
)


@_attrs_define
class GitHubPullRequestDetail:
    """
    Attributes:
        repository (str):
        number (int):
        url (str):
        title (str):
        state (str):
        is_draft (bool):
        is_merged (bool):
        review_status (str):
        base_ref_name (str):
        head_ref_name (str):
        requested_reviewers (list[str]):
        requested_reviewer_count (int):
        labels (list[str]):
        label_count (int):
        changed_files (int):
        additions (int):
        deletions (int):
        commit_count (int):
        review_count (int):
        comment_count (int):
        check_count (int):
        review_status_complete (bool):
        mission_id (None | str | Unset):
        body (None | str | Unset):
        mergeable_state (None | str | Unset):
        head_sha (None | str | Unset):
        author_login (None | str | Unset):
        merged_by_login (None | str | Unset):
        created_utc (datetime.datetime | None | Unset):
        updated_utc (datetime.datetime | None | Unset):
        merged_utc (datetime.datetime | None | Unset):
    """

    repository: str
    number: int
    url: str
    title: str
    state: str
    is_draft: bool
    is_merged: bool
    review_status: str
    base_ref_name: str
    head_ref_name: str
    requested_reviewers: list[str]
    requested_reviewer_count: int
    labels: list[str]
    label_count: int
    changed_files: int
    additions: int
    deletions: int
    commit_count: int
    review_count: int
    comment_count: int
    check_count: int
    review_status_complete: bool
    mission_id: None | str | Unset = UNSET
    body: None | str | Unset = UNSET
    mergeable_state: None | str | Unset = UNSET
    head_sha: None | str | Unset = UNSET
    author_login: None | str | Unset = UNSET
    merged_by_login: None | str | Unset = UNSET
    created_utc: datetime.datetime | None | Unset = UNSET
    updated_utc: datetime.datetime | None | Unset = UNSET
    merged_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        repository = self.repository

        number = self.number

        url = self.url

        title = self.title

        state = self.state

        is_draft = self.is_draft

        is_merged = self.is_merged

        review_status = self.review_status

        base_ref_name = self.base_ref_name

        head_ref_name = self.head_ref_name

        requested_reviewers = self.requested_reviewers

        requested_reviewer_count = self.requested_reviewer_count

        labels = self.labels

        label_count = self.label_count

        changed_files = self.changed_files

        additions = self.additions

        deletions = self.deletions

        commit_count = self.commit_count

        review_count = self.review_count

        comment_count = self.comment_count

        check_count = self.check_count

        review_status_complete = self.review_status_complete

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        body: None | str | Unset
        if isinstance(self.body, Unset):
            body = UNSET
        else:
            body = self.body

        mergeable_state: None | str | Unset
        if isinstance(self.mergeable_state, Unset):
            mergeable_state = UNSET
        else:
            mergeable_state = self.mergeable_state

        head_sha: None | str | Unset
        if isinstance(self.head_sha, Unset):
            head_sha = UNSET
        else:
            head_sha = self.head_sha

        author_login: None | str | Unset
        if isinstance(self.author_login, Unset):
            author_login = UNSET
        else:
            author_login = self.author_login

        merged_by_login: None | str | Unset
        if isinstance(self.merged_by_login, Unset):
            merged_by_login = UNSET
        else:
            merged_by_login = self.merged_by_login

        created_utc: None | str | Unset
        if isinstance(self.created_utc, Unset):
            created_utc = UNSET
        elif isinstance(self.created_utc, datetime.datetime):
            created_utc = utc_text(self.created_utc)
        else:
            created_utc = self.created_utc

        updated_utc: None | str | Unset
        if isinstance(self.updated_utc, Unset):
            updated_utc = UNSET
        elif isinstance(self.updated_utc, datetime.datetime):
            updated_utc = utc_text(self.updated_utc)
        else:
            updated_utc = self.updated_utc

        merged_utc: None | str | Unset
        if isinstance(self.merged_utc, Unset):
            merged_utc = UNSET
        elif isinstance(self.merged_utc, datetime.datetime):
            merged_utc = utc_text(self.merged_utc)
        else:
            merged_utc = self.merged_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Repository": repository,
                "Number": number,
                "Url": url,
                "Title": title,
                "State": state,
                "IsDraft": is_draft,
                "IsMerged": is_merged,
                "ReviewStatus": review_status,
                "BaseRefName": base_ref_name,
                "HeadRefName": head_ref_name,
                "RequestedReviewers": requested_reviewers,
                "RequestedReviewerCount": requested_reviewer_count,
                "Labels": labels,
                "LabelCount": label_count,
                "ChangedFiles": changed_files,
                "Additions": additions,
                "Deletions": deletions,
                "CommitCount": commit_count,
                "ReviewCount": review_count,
                "CommentCount": comment_count,
                "CheckCount": check_count,
                "ReviewStatusComplete": review_status_complete,
            }
        )
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if body is not UNSET:
            field_dict["Body"] = body
        if mergeable_state is not UNSET:
            field_dict["MergeableState"] = mergeable_state
        if head_sha is not UNSET:
            field_dict["HeadSha"] = head_sha
        if author_login is not UNSET:
            field_dict["AuthorLogin"] = author_login
        if merged_by_login is not UNSET:
            field_dict["MergedByLogin"] = merged_by_login
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if updated_utc is not UNSET:
            field_dict["UpdatedUtc"] = updated_utc
        if merged_utc is not UNSET:
            field_dict["MergedUtc"] = merged_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        repository = d.pop("Repository")

        number = d.pop("Number")

        url = d.pop("Url")

        title = d.pop("Title")

        state = d.pop("State")

        is_draft = d.pop("IsDraft")

        is_merged = d.pop("IsMerged")

        review_status = d.pop("ReviewStatus")

        base_ref_name = d.pop("BaseRefName")

        head_ref_name = d.pop("HeadRefName")

        requested_reviewers = cast(list[str], d.pop("RequestedReviewers"))

        requested_reviewer_count = d.pop("RequestedReviewerCount")

        labels = cast(list[str], d.pop("Labels"))

        label_count = d.pop("LabelCount")

        changed_files = d.pop("ChangedFiles")

        additions = d.pop("Additions")

        deletions = d.pop("Deletions")

        commit_count = d.pop("CommitCount")

        review_count = d.pop("ReviewCount")

        comment_count = d.pop("CommentCount")

        check_count = d.pop("CheckCount")

        review_status_complete = d.pop("ReviewStatusComplete")

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body = _parse_body(d.pop("Body", UNSET))

        def _parse_mergeable_state(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mergeable_state = _parse_mergeable_state(d.pop("MergeableState", UNSET))

        def _parse_head_sha(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        head_sha = _parse_head_sha(d.pop("HeadSha", UNSET))

        def _parse_author_login(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_login = _parse_author_login(d.pop("AuthorLogin", UNSET))

        def _parse_merged_by_login(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        merged_by_login = _parse_merged_by_login(d.pop("MergedByLogin", UNSET))

        def _parse_created_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                created_utc_type_0 = datetime.datetime.fromisoformat(data)

                return created_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        created_utc = _parse_created_utc(d.pop("CreatedUtc", UNSET))

        def _parse_updated_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                updated_utc_type_0 = datetime.datetime.fromisoformat(data)

                return updated_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        updated_utc = _parse_updated_utc(d.pop("UpdatedUtc", UNSET))

        def _parse_merged_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                merged_utc_type_0 = datetime.datetime.fromisoformat(data)

                return merged_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        merged_utc = _parse_merged_utc(d.pop("MergedUtc", UNSET))

        git_hub_pull_request_detail = cls(
            repository=repository,
            number=number,
            url=url,
            title=title,
            state=state,
            is_draft=is_draft,
            is_merged=is_merged,
            review_status=review_status,
            base_ref_name=base_ref_name,
            head_ref_name=head_ref_name,
            requested_reviewers=requested_reviewers,
            requested_reviewer_count=requested_reviewer_count,
            labels=labels,
            label_count=label_count,
            changed_files=changed_files,
            additions=additions,
            deletions=deletions,
            commit_count=commit_count,
            review_count=review_count,
            comment_count=comment_count,
            check_count=check_count,
            review_status_complete=review_status_complete,
            mission_id=mission_id,
            body=body,
            mergeable_state=mergeable_state,
            head_sha=head_sha,
            author_login=author_login,
            merged_by_login=merged_by_login,
            created_utc=created_utc,
            updated_utc=updated_utc,
            merged_utc=merged_utc,
        )

        git_hub_pull_request_detail.additional_properties = d
        return git_hub_pull_request_detail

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
