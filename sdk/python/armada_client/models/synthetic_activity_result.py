from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.synthetic_activity_result_created import SyntheticActivityResultCreated


T = TypeVar("T", bound="SyntheticActivityResult")

_WIRE_NAMES = camel_names(
    "BatchId",
    "HarborId",
    "VesselId",
    "Created",
    "Existing",
)


@_attrs_define
class SyntheticActivityResult:
    """
    Attributes:
        batch_id (str):
        harbor_id (str):
        vessel_id (str):
        created (SyntheticActivityResultCreated):
        existing (int):
    """

    batch_id: str
    harbor_id: str
    vessel_id: str
    created: SyntheticActivityResultCreated
    existing: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        batch_id = self.batch_id

        harbor_id = self.harbor_id

        vessel_id = self.vessel_id

        created = self.created.to_dict()

        existing = self.existing

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BatchId": batch_id,
                "HarborId": harbor_id,
                "VesselId": vessel_id,
                "Created": created,
                "Existing": existing,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.synthetic_activity_result_created import SyntheticActivityResultCreated  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch_id = d.pop("BatchId")

        harbor_id = d.pop("HarborId")

        vessel_id = d.pop("VesselId")

        created = SyntheticActivityResultCreated.from_dict(d.pop("Created"))

        existing = d.pop("Existing")

        synthetic_activity_result = cls(
            batch_id=batch_id,
            harbor_id=harbor_id,
            vessel_id=vessel_id,
            created=created,
            existing=existing,
        )

        synthetic_activity_result.additional_properties = d
        return synthetic_activity_result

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
