from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="TokenUsageSyntheticResult")

_WIRE_NAMES = camel_names(
    "BatchId",
    "SourceId",
    "Created",
    "Existing",
    "FromUtc",
    "ToUtc",
    "TotalTokens",
)


@_attrs_define
class TokenUsageSyntheticResult:
    """
    Attributes:
        batch_id (str):
        source_id (str):
        created (int):
        existing (int):
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
        total_tokens (int):
    """

    batch_id: str
    source_id: str
    created: int
    existing: int
    from_utc: datetime.datetime
    to_utc: datetime.datetime
    total_tokens: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        batch_id = self.batch_id

        source_id = self.source_id

        created = self.created

        existing = self.existing

        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        total_tokens = self.total_tokens

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BatchId": batch_id,
                "SourceId": source_id,
                "Created": created,
                "Existing": existing,
                "FromUtc": from_utc,
                "ToUtc": to_utc,
                "TotalTokens": total_tokens,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch_id = d.pop("BatchId")

        source_id = d.pop("SourceId")

        created = d.pop("Created")

        existing = d.pop("Existing")

        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        total_tokens = d.pop("TotalTokens")

        token_usage_synthetic_result = cls(
            batch_id=batch_id,
            source_id=source_id,
            created=created,
            existing=existing,
            from_utc=from_utc,
            to_utc=to_utc,
            total_tokens=total_tokens,
        )

        token_usage_synthetic_result.additional_properties = d
        return token_usage_synthetic_result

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
