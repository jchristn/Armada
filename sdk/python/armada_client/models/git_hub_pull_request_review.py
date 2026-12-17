from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="GitHubPullRequestReview")

_WIRE_NAMES = camel_names(
    "State",
    "ReviewerLogin",
    "Body",
    "SubmittedUtc",
)


@_attrs_define
class GitHubPullRequestReview:
    """
    Attributes:
        state (str):
        reviewer_login (None | str | Unset):
        body (None | str | Unset):
        submitted_utc (datetime.datetime | None | Unset):
    """

    state: str
    reviewer_login: None | str | Unset = UNSET
    body: None | str | Unset = UNSET
    submitted_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        state = self.state

        reviewer_login: None | str | Unset
        if isinstance(self.reviewer_login, Unset):
            reviewer_login = UNSET
        else:
            reviewer_login = self.reviewer_login

        body: None | str | Unset
        if isinstance(self.body, Unset):
            body = UNSET
        else:
            body = self.body

        submitted_utc: None | str | Unset
        if isinstance(self.submitted_utc, Unset):
            submitted_utc = UNSET
        elif isinstance(self.submitted_utc, datetime.datetime):
            submitted_utc = utc_text(self.submitted_utc)
        else:
            submitted_utc = self.submitted_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "State": state,
            }
        )
        if reviewer_login is not UNSET:
            field_dict["ReviewerLogin"] = reviewer_login
        if body is not UNSET:
            field_dict["Body"] = body
        if submitted_utc is not UNSET:
            field_dict["SubmittedUtc"] = submitted_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        state = d.pop("State")

        def _parse_reviewer_login(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reviewer_login = _parse_reviewer_login(d.pop("ReviewerLogin", UNSET))

        def _parse_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body = _parse_body(d.pop("Body", UNSET))

        def _parse_submitted_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                submitted_utc_type_0 = datetime.datetime.fromisoformat(data)

                return submitted_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        submitted_utc = _parse_submitted_utc(d.pop("SubmittedUtc", UNSET))

        git_hub_pull_request_review = cls(
            state=state,
            reviewer_login=reviewer_login,
            body=body,
            submitted_utc=submitted_utc,
        )

        git_hub_pull_request_review.additional_properties = d
        return git_hub_pull_request_review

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
