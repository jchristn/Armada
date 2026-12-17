from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.token_usage_synthetic_record import TokenUsageSyntheticRecord


T = TypeVar("T", bound="TokenUsageSyntheticRequest")

_WIRE_NAMES = camel_names(
    "BatchId",
    "Records",
)


@_attrs_define
class TokenUsageSyntheticRequest:
    """
    Attributes:
        batch_id (str | Unset):
        records (list[TokenUsageSyntheticRecord] | Unset):
    """

    batch_id: str | Unset = UNSET
    records: list[TokenUsageSyntheticRecord] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        batch_id = self.batch_id

        records: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.records, Unset):
            records = []
            for records_item_data in self.records:
                records_item = records_item_data.to_dict()
                records.append(records_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if batch_id is not UNSET:
            field_dict["BatchId"] = batch_id
        if records is not UNSET:
            field_dict["Records"] = records

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.token_usage_synthetic_record import TokenUsageSyntheticRecord  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch_id = d.pop("BatchId", UNSET)

        _records = d.pop("Records", UNSET)
        records: list[TokenUsageSyntheticRecord] | Unset = UNSET
        if _records is not UNSET:
            records = []
            for records_item_data in _records:
                records_item = TokenUsageSyntheticRecord.from_dict(records_item_data)

                records.append(records_item)

        token_usage_synthetic_request = cls(
            batch_id=batch_id,
            records=records,
        )

        token_usage_synthetic_request.additional_properties = d
        return token_usage_synthetic_request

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
