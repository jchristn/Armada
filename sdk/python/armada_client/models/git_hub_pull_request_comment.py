from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="GitHubPullRequestComment")

_WIRE_NAMES = camel_names(
    "AuthorLogin",
    "Body",
    "Url",
    "CreatedUtc",
)


@_attrs_define
class GitHubPullRequestComment:
    """
    Attributes:
        author_login (None | str | Unset):
        body (None | str | Unset):
        url (None | str | Unset):
        created_utc (datetime.datetime | None | Unset):
    """

    author_login: None | str | Unset = UNSET
    body: None | str | Unset = UNSET
    url: None | str | Unset = UNSET
    created_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        author_login: None | str | Unset
        if isinstance(self.author_login, Unset):
            author_login = UNSET
        else:
            author_login = self.author_login

        body: None | str | Unset
        if isinstance(self.body, Unset):
            body = UNSET
        else:
            body = self.body

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        created_utc: None | str | Unset
        if isinstance(self.created_utc, Unset):
            created_utc = UNSET
        elif isinstance(self.created_utc, datetime.datetime):
            created_utc = utc_text(self.created_utc)
        else:
            created_utc = self.created_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if author_login is not UNSET:
            field_dict["AuthorLogin"] = author_login
        if body is not UNSET:
            field_dict["Body"] = body
        if url is not UNSET:
            field_dict["Url"] = url
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_author_login(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_login = _parse_author_login(d.pop("AuthorLogin", UNSET))

        def _parse_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body = _parse_body(d.pop("Body", UNSET))

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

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

        git_hub_pull_request_comment = cls(
            author_login=author_login,
            body=body,
            url=url,
            created_utc=created_utc,
        )

        git_hub_pull_request_comment.additional_properties = d
        return git_hub_pull_request_comment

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
