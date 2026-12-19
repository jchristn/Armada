from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.harbor_connection_status_enum import HarborConnectionStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.harbor_employee_metrics import HarborEmployeeMetrics
    from ..models.harbor_job_metrics import HarborJobMetrics
    from ..models.harbor_launch_speed import HarborLaunchSpeed
    from ..models.harbor_link_metrics import HarborLinkMetrics
    from ..models.harbor_slot_metrics import HarborSlotMetrics
    from ..models.harbor_token_metrics import HarborTokenMetrics


T = TypeVar("T", bound="HarborMetrics")

_WIRE_NAMES = camel_names(
    "HarborId",
    "HarborName",
    "Range",
    "FromUtc",
    "ToUtc",
    "BucketMinutes",
    "BucketCount",
    "GeneratedUtc",
    "ConnectionStatus",
    "Jobs",
    "Slots",
    "LaunchSpeed",
    "Link",
    "Tokens",
    "Employees",
    "EmployeesWithheld",
)


@_attrs_define
class HarborMetrics:
    """
    Attributes:
        harbor_id (str):
        harbor_name (str):
        range_ (str):
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
        bucket_minutes (int):
        bucket_count (int):
        generated_utc (datetime.datetime):
        connection_status (HarborConnectionStatusEnum):
        jobs (HarborJobMetrics):
        slots (HarborSlotMetrics):
        launch_speed (list[HarborLaunchSpeed]):
        link (HarborLinkMetrics):
        tokens (HarborTokenMetrics):
        employees (list[HarborEmployeeMetrics]):
        employees_withheld (None | str | Unset):
    """

    harbor_id: str
    harbor_name: str
    range_: str
    from_utc: datetime.datetime
    to_utc: datetime.datetime
    bucket_minutes: int
    bucket_count: int
    generated_utc: datetime.datetime
    connection_status: HarborConnectionStatusEnum
    jobs: HarborJobMetrics
    slots: HarborSlotMetrics
    launch_speed: list[HarborLaunchSpeed]
    link: HarborLinkMetrics
    tokens: HarborTokenMetrics
    employees: list[HarborEmployeeMetrics]
    employees_withheld: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        harbor_id = self.harbor_id

        harbor_name = self.harbor_name

        range_ = self.range_

        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        bucket_minutes = self.bucket_minutes

        bucket_count = self.bucket_count

        generated_utc = utc_text(self.generated_utc)

        connection_status = self.connection_status.value

        jobs = self.jobs.to_dict()

        slots = self.slots.to_dict()

        launch_speed = []
        for launch_speed_item_data in self.launch_speed:
            launch_speed_item = launch_speed_item_data.to_dict()
            launch_speed.append(launch_speed_item)

        link = self.link.to_dict()

        tokens = self.tokens.to_dict()

        employees = []
        for employees_item_data in self.employees:
            employees_item = employees_item_data.to_dict()
            employees.append(employees_item)

        employees_withheld: None | str | Unset
        if isinstance(self.employees_withheld, Unset):
            employees_withheld = UNSET
        else:
            employees_withheld = self.employees_withheld

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "HarborId": harbor_id,
                "HarborName": harbor_name,
                "Range": range_,
                "FromUtc": from_utc,
                "ToUtc": to_utc,
                "BucketMinutes": bucket_minutes,
                "BucketCount": bucket_count,
                "GeneratedUtc": generated_utc,
                "ConnectionStatus": connection_status,
                "Jobs": jobs,
                "Slots": slots,
                "LaunchSpeed": launch_speed,
                "Link": link,
                "Tokens": tokens,
                "Employees": employees,
            }
        )
        if employees_withheld is not UNSET:
            field_dict["EmployeesWithheld"] = employees_withheld

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.harbor_employee_metrics import HarborEmployeeMetrics  # noqa: PLC0415
        from ..models.harbor_job_metrics import HarborJobMetrics  # noqa: PLC0415
        from ..models.harbor_launch_speed import HarborLaunchSpeed  # noqa: PLC0415
        from ..models.harbor_link_metrics import HarborLinkMetrics  # noqa: PLC0415
        from ..models.harbor_slot_metrics import HarborSlotMetrics  # noqa: PLC0415
        from ..models.harbor_token_metrics import HarborTokenMetrics  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        harbor_id = d.pop("HarborId")

        harbor_name = d.pop("HarborName")

        range_ = d.pop("Range")

        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        bucket_minutes = d.pop("BucketMinutes")

        bucket_count = d.pop("BucketCount")

        generated_utc = datetime.datetime.fromisoformat(d.pop("GeneratedUtc"))

        connection_status = HarborConnectionStatusEnum(d.pop("ConnectionStatus"))

        jobs = HarborJobMetrics.from_dict(d.pop("Jobs"))

        slots = HarborSlotMetrics.from_dict(d.pop("Slots"))

        launch_speed = []
        _launch_speed = d.pop("LaunchSpeed")
        for launch_speed_item_data in _launch_speed:
            launch_speed_item = HarborLaunchSpeed.from_dict(launch_speed_item_data)

            launch_speed.append(launch_speed_item)

        link = HarborLinkMetrics.from_dict(d.pop("Link"))

        tokens = HarborTokenMetrics.from_dict(d.pop("Tokens"))

        employees = []
        _employees = d.pop("Employees")
        for employees_item_data in _employees:
            employees_item = HarborEmployeeMetrics.from_dict(employees_item_data)

            employees.append(employees_item)

        def _parse_employees_withheld(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employees_withheld = _parse_employees_withheld(d.pop("EmployeesWithheld", UNSET))

        harbor_metrics = cls(
            harbor_id=harbor_id,
            harbor_name=harbor_name,
            range_=range_,
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            bucket_count=bucket_count,
            generated_utc=generated_utc,
            connection_status=connection_status,
            jobs=jobs,
            slots=slots,
            launch_speed=launch_speed,
            link=link,
            tokens=tokens,
            employees=employees,
            employees_withheld=employees_withheld,
        )

        harbor_metrics.additional_properties = d
        return harbor_metrics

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
