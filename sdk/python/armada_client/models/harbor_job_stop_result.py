from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.harbor_job_stop_status_enum import HarborJobStopStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.harbor_job_record import HarborJobRecord


T = TypeVar("T", bound="HarborJobStopResult")

_WIRE_NAMES = camel_names(
    "Status",
    "Message",
    "Job",
)


@_attrs_define
class HarborJobStopResult:
    """
    Attributes:
        status (HarborJobStopStatusEnum):
        message (str):
        job (HarborJobRecord | None | Unset):
    """

    status: HarborJobStopStatusEnum
    message: str
    job: HarborJobRecord | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.harbor_job_record import HarborJobRecord  # noqa: PLC0415

        status = self.status.value

        message = self.message

        job: dict[str, Any] | None | Unset
        if isinstance(self.job, Unset):
            job = UNSET
        elif isinstance(self.job, HarborJobRecord):
            job = self.job.to_dict()
        else:
            job = self.job

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "Message": message,
            }
        )
        if job is not UNSET:
            field_dict["Job"] = job

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_job_record import HarborJobRecord  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = HarborJobStopStatusEnum(d.pop("Status"))

        message = d.pop("Message")

        def _parse_job(data: object) -> HarborJobRecord | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                job_type_0 = HarborJobRecord.from_dict(data)

                return job_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(HarborJobRecord | None | Unset, data)

        job = _parse_job(d.pop("Job", UNSET))

        harbor_job_stop_result = cls(
            status=status,
            message=message,
            job=job,
        )

        harbor_job_stop_result.additional_properties = d
        return harbor_job_stop_result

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
