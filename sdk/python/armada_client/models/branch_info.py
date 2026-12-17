from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BranchInfo")

_WIRE_NAMES = camel_names(
    "Name",
    "IsCurrent",
    "IsDefault",
    "Ahead",
    "Behind",
    "CommitHash",
    "CommitSubject",
    "CommitDate",
)


@_attrs_define
class BranchInfo:
    """
    Attributes:
        name (str):
        is_current (bool):
        is_default (bool):
        ahead (int):
        behind (int):
        commit_hash (None | str | Unset):
        commit_subject (None | str | Unset):
        commit_date (datetime.datetime | None | Unset):
    """

    name: str
    is_current: bool
    is_default: bool
    ahead: int
    behind: int
    commit_hash: None | str | Unset = UNSET
    commit_subject: None | str | Unset = UNSET
    commit_date: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        is_current = self.is_current

        is_default = self.is_default

        ahead = self.ahead

        behind = self.behind

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        commit_subject: None | str | Unset
        if isinstance(self.commit_subject, Unset):
            commit_subject = UNSET
        else:
            commit_subject = self.commit_subject

        commit_date: None | str | Unset
        if isinstance(self.commit_date, Unset):
            commit_date = UNSET
        elif isinstance(self.commit_date, datetime.datetime):
            commit_date = utc_text(self.commit_date)
        else:
            commit_date = self.commit_date

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "IsCurrent": is_current,
                "IsDefault": is_default,
                "Ahead": ahead,
                "Behind": behind,
            }
        )
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if commit_subject is not UNSET:
            field_dict["CommitSubject"] = commit_subject
        if commit_date is not UNSET:
            field_dict["CommitDate"] = commit_date

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        is_current = d.pop("IsCurrent")

        is_default = d.pop("IsDefault")

        ahead = d.pop("Ahead")

        behind = d.pop("Behind")

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_commit_subject(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_subject = _parse_commit_subject(d.pop("CommitSubject", UNSET))

        def _parse_commit_date(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                commit_date_type_0 = datetime.datetime.fromisoformat(data)

                return commit_date_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        commit_date = _parse_commit_date(d.pop("CommitDate", UNSET))

        branch_info = cls(
            name=name,
            is_current=is_current,
            is_default=is_default,
            ahead=ahead,
            behind=behind,
            commit_hash=commit_hash,
            commit_subject=commit_subject,
            commit_date=commit_date,
        )

        branch_info.additional_properties = d
        return branch_info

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
