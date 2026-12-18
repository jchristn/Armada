from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.agent_task import AgentTask
    from ..models.agent_task_event import AgentTaskEvent
    from ..models.agent_task_fan_out import AgentTaskFanOut


T = TypeVar("T", bound="AgentTaskDetail")

_WIRE_NAMES = camel_names(
    "Task",
    "Events",
    "FanOut",
)


@_attrs_define
class AgentTaskDetail:
    """
    Attributes:
        task (AgentTask):
        events (list[AgentTaskEvent]):
        fan_out (AgentTaskFanOut | None | Unset):
    """

    task: AgentTask
    events: list[AgentTaskEvent]
    fan_out: AgentTaskFanOut | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.agent_task_fan_out import AgentTaskFanOut  # noqa: PLC0415

        task = self.task.to_dict()

        events = []
        for events_item_data in self.events:
            events_item = events_item_data.to_dict()
            events.append(events_item)

        fan_out: dict[str, Any] | None | Unset
        if isinstance(self.fan_out, Unset):
            fan_out = UNSET
        elif isinstance(self.fan_out, AgentTaskFanOut):
            fan_out = self.fan_out.to_dict()
        else:
            fan_out = self.fan_out

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Task": task,
                "Events": events,
            }
        )
        if fan_out is not UNSET:
            field_dict["FanOut"] = fan_out

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.agent_task import AgentTask  # noqa: PLC0415
        from ..models.agent_task_event import AgentTaskEvent  # noqa: PLC0415
        from ..models.agent_task_fan_out import AgentTaskFanOut  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        task = AgentTask.from_dict(d.pop("Task"))

        events = []
        _events = d.pop("Events")
        for events_item_data in _events:
            events_item = AgentTaskEvent.from_dict(events_item_data)

            events.append(events_item)

        def _parse_fan_out(data: object) -> AgentTaskFanOut | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                fan_out_type_0 = AgentTaskFanOut.from_dict(data)

                return fan_out_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentTaskFanOut | None | Unset, data)

        fan_out = _parse_fan_out(d.pop("FanOut", UNSET))

        agent_task_detail = cls(
            task=task,
            events=events,
            fan_out=fan_out,
        )

        agent_task_detail.additional_properties = d
        return agent_task_detail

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
