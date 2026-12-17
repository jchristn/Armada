from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.vessel_import_batch import VesselImportBatch
    from ..models.vessel_import_item import VesselImportItem


T = TypeVar("T", bound="VesselImportResponse")

_WIRE_NAMES = camel_names(
    "BatchId",
    "RunsInBackground",
    "Items",
    "JobId",
    "Batch",
)


@_attrs_define
class VesselImportResponse:
    """
    Attributes:
        batch_id (str):
        runs_in_background (bool):
        items (list[VesselImportItem]):
        job_id (None | str | Unset):
        batch (None | Unset | VesselImportBatch):
    """

    batch_id: str
    runs_in_background: bool
    items: list[VesselImportItem]
    job_id: None | str | Unset = UNSET
    batch: None | Unset | VesselImportBatch = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.vessel_import_batch import VesselImportBatch  # noqa: PLC0415

        batch_id = self.batch_id

        runs_in_background = self.runs_in_background

        items = []
        for items_item_data in self.items:
            items_item = items_item_data.to_dict()
            items.append(items_item)

        job_id: None | str | Unset
        if isinstance(self.job_id, Unset):
            job_id = UNSET
        else:
            job_id = self.job_id

        batch: dict[str, Any] | None | Unset
        if isinstance(self.batch, Unset):
            batch = UNSET
        elif isinstance(self.batch, VesselImportBatch):
            batch = self.batch.to_dict()
        else:
            batch = self.batch

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BatchId": batch_id,
                "RunsInBackground": runs_in_background,
                "Items": items,
            }
        )
        if job_id is not UNSET:
            field_dict["JobId"] = job_id
        if batch is not UNSET:
            field_dict["Batch"] = batch

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_import_batch import VesselImportBatch  # noqa: PLC0415
        from ..models.vessel_import_item import VesselImportItem  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        batch_id = d.pop("BatchId")

        runs_in_background = d.pop("RunsInBackground")

        items = []
        _items = d.pop("Items")
        for items_item_data in _items:
            items_item = VesselImportItem.from_dict(items_item_data)

            items.append(items_item)

        def _parse_job_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        job_id = _parse_job_id(d.pop("JobId", UNSET))

        def _parse_batch(data: object) -> None | Unset | VesselImportBatch:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                batch_type_0 = VesselImportBatch.from_dict(data)

                return batch_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselImportBatch, data)

        batch = _parse_batch(d.pop("Batch", UNSET))

        vessel_import_response = cls(
            batch_id=batch_id,
            runs_in_background=runs_in_background,
            items=items,
            job_id=job_id,
            batch=batch,
        )

        vessel_import_response.additional_properties = d
        return vessel_import_response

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
