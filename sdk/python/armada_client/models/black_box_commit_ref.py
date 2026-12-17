from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxCommitRef")

_WIRE_NAMES = camel_names(
    "CommitHash",
    "Subject",
    "Author",
    "CommittedUtc",
    "MissionId",
)


@_attrs_define
class BlackBoxCommitRef:
    """
    Attributes:
        commit_hash (str):
        subject (None | str | Unset):
        author (None | str | Unset):
        committed_utc (datetime.datetime | None | Unset):
        mission_id (None | str | Unset):
    """

    commit_hash: str
    subject: None | str | Unset = UNSET
    author: None | str | Unset = UNSET
    committed_utc: datetime.datetime | None | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        commit_hash = self.commit_hash

        subject: None | str | Unset
        if isinstance(self.subject, Unset):
            subject = UNSET
        else:
            subject = self.subject

        author: None | str | Unset
        if isinstance(self.author, Unset):
            author = UNSET
        else:
            author = self.author

        committed_utc: None | str | Unset
        if isinstance(self.committed_utc, Unset):
            committed_utc = UNSET
        elif isinstance(self.committed_utc, datetime.datetime):
            committed_utc = utc_text(self.committed_utc)
        else:
            committed_utc = self.committed_utc

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CommitHash": commit_hash,
            }
        )
        if subject is not UNSET:
            field_dict["Subject"] = subject
        if author is not UNSET:
            field_dict["Author"] = author
        if committed_utc is not UNSET:
            field_dict["CommittedUtc"] = committed_utc
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        commit_hash = d.pop("CommitHash")

        def _parse_subject(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject = _parse_subject(d.pop("Subject", UNSET))

        def _parse_author(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author = _parse_author(d.pop("Author", UNSET))

        def _parse_committed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                committed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return committed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        committed_utc = _parse_committed_utc(d.pop("CommittedUtc", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        black_box_commit_ref = cls(
            commit_hash=commit_hash,
            subject=subject,
            author=author,
            committed_utc=committed_utc,
            mission_id=mission_id,
        )

        black_box_commit_ref.additional_properties = d
        return black_box_commit_ref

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
