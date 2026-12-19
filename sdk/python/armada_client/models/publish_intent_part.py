from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.publish_intent_part_state_enum import PublishIntentPartStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="PublishIntentPart")

_WIRE_NAMES = camel_names(
    "IntentId",
    "Ordinal",
    "Name",
    "State",
    "Digest",
    "PushedUtc",
)


@_attrs_define
class PublishIntentPart:
    """
    Attributes:
        intent_id (str):
        ordinal (int):
        name (str):
        state (PublishIntentPartStateEnum):
        digest (None | str | Unset):
        pushed_utc (datetime.datetime | None | Unset):
    """

    intent_id: str
    ordinal: int
    name: str
    state: PublishIntentPartStateEnum
    digest: None | str | Unset = UNSET
    pushed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        intent_id = self.intent_id

        ordinal = self.ordinal

        name = self.name

        state = self.state.value

        digest: None | str | Unset
        if isinstance(self.digest, Unset):
            digest = UNSET
        else:
            digest = self.digest

        pushed_utc: None | str | Unset
        if isinstance(self.pushed_utc, Unset):
            pushed_utc = UNSET
        elif isinstance(self.pushed_utc, datetime.datetime):
            pushed_utc = utc_text(self.pushed_utc)
        else:
            pushed_utc = self.pushed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "IntentId": intent_id,
                "Ordinal": ordinal,
                "Name": name,
                "State": state,
            }
        )
        if digest is not UNSET:
            field_dict["Digest"] = digest
        if pushed_utc is not UNSET:
            field_dict["PushedUtc"] = pushed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        intent_id = d.pop("IntentId")

        ordinal = d.pop("Ordinal")

        name = d.pop("Name")

        state = PublishIntentPartStateEnum(d.pop("State"))

        def _parse_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        digest = _parse_digest(d.pop("Digest", UNSET))

        def _parse_pushed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                pushed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return pushed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        pushed_utc = _parse_pushed_utc(d.pop("PushedUtc", UNSET))

        publish_intent_part = cls(
            intent_id=intent_id,
            ordinal=ordinal,
            name=name,
            state=state,
            digest=digest,
            pushed_utc=pushed_utc,
        )

        publish_intent_part.additional_properties = d
        return publish_intent_part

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
